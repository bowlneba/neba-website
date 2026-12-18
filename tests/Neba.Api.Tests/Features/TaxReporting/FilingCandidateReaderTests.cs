using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class FilingCandidateReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private Task<IReadOnlyList<SeededBowler>> SeedAsync(CancellationToken ct)
        => TaxFilingSeed.BowlersAsync(
            fixture,
            [("Ann", "Archer", "523456781", 2_500m), ("Ben", "Baker", "523456782", 100m), ("Cal", "Carter", "523456783", 50m)],
            ct);

    private async Task<IReadOnlyList<FilingCandidateRow>> ReadAsync(CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object)
            .ReadAsync(TaxForm.Misc1099, TaxFilingSeed.Year, ct);
    }

    [Fact(DisplayName = "The read should hold reportable bowlers and anyone with a return, and nobody else")]
    public async Task ReadAsync_ShouldListReportableAndReturned()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        await TaxFilingSeed.DraftsAsync(fixture, [bowlers[1]], ct);

        // Act
        var rows = await ReadAsync(ct);

        // Assert
        rows.Select(row => row.Candidate.BowlerId).ShouldBe([bowlers[0].Id, bowlers[1].Id], ignoreOrder: true);
        var reportable = rows.Single(row => row.Candidate.BowlerId == bowlers[0].Id);
        reportable.Candidate.IsAtOrOverThreshold.ShouldBeTrue();
        reportable.Candidate.Earnings.Total.ShouldBe(2_500m);
        reportable.Latest.ShouldBeNull();
        FilingCandidateRules.BlockReasons(reportable.Candidate).ShouldBeEmpty();
        var returned = rows.Single(row => row.Candidate.BowlerId == bowlers[1].Id);
        returned.Candidate.IsAtOrOverThreshold.ShouldBeFalse();
        returned.Candidate.Earnings.Total.ShouldBe(100m);
        returned.Latest.ShouldNotBeNull().Status.ShouldBe(TaxReturnStatus.Prepared);
    }

    [Fact(DisplayName = "Asking for some bowlers should return only those, with an unknown id left out")]
    public async Task ReadAsync_ShouldReturnOnlyTheBowlersAsked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        await using var db = fixture.CreateDbContext();
        var reader = TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object);

        // Act
        var rows = await reader.ReadAsync(
            TaxForm.Misc1099, TaxFilingSeed.Year, [bowlers[2].Id, BowlerId.New()], ct);

        // Assert
        rows.ShouldHaveSingleItem().Candidate.BowlerId.ShouldBe(bowlers[2].Id);
    }

    [Fact(DisplayName = "An SSN on another bowler's live return should be flagged")]
    public async Task ReadAsync_ShouldFlagSharedSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var draft = TaxReturnDraftInputFactory.Create(ssnHash: TestBowlerPii.Hash(bowlers[0].Ssn).Value);
        await TaxFilingSeed.SaveAsync(
            fixture, [prepare], [TaxReturnFactory.CreatePrepared(prepare, bowlers[1].Id, draft)], ct);

        // Act
        var rows = await ReadAsync(ct);

        // Assert
        rows.Single(row => row.Candidate.BowlerId == bowlers[0].Id).Candidate.SharesSsn.ShouldBeTrue();
        rows.Single(row => row.Candidate.BowlerId == bowlers[1].Id).Candidate.SharesSsn.ShouldBeFalse();
    }

    [Fact(DisplayName = "The newest return should be the latest one")]
    public async Task ReadAsync_ShouldTakeLatestReturn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var rejected = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id);
        rejected.Reject("R00-000001", "TIN", TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [rejected], ct);
        var again = TaxFilingFactory.CreateCompleted();
        await TaxFilingSeed.SaveAsync(
            fixture, [again], [TaxReturnFactory.CreatePrepared(again, bowlers[0].Id, recordId: "record-again")], ct);

        // Act
        var rows = await ReadAsync(ct);

        // Assert
        rows.ShouldHaveSingleItem().Latest.ShouldNotBeNull().Status.ShouldBe(TaxReturnStatus.Prepared);
    }

    [Fact(DisplayName = "Totals should add prizes and Series payouts, and omit a bowler with none")]
    public async Task ReadTotalsAsync_ShouldAddSeries()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var season = TaxReportingSeed.WideSeason();
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Seasons.Add(season);
            await seed.SaveChangesAsync(ct);
        }

        await TaxReportingSeed.SeedSeriesAsync(
            fixture,
            season,
            "Summer",
            new DateOnly(TaxFilingSeed.Year, 7, 1),
            new DateOnly(TaxFilingSeed.Year, 8, 1),
            finalistCount: 1,
            cancelPlacement: false,
            [(1, bowlers[0].Id, 300m)],
            ct);
        await using var db = fixture.CreateDbContext();
        var source = TaxFilingSeed.Sources(db).Single(candidate => candidate.Form == TaxForm.Misc1099);

        // Act
        var totals = await source.ReadTotalsAsync(TaxFilingSeed.Year, [bowlers[0].Id, BowlerId.New()], ct);

        // Assert
        var total = totals.ShouldHaveSingleItem();
        total.Key.ShouldBe(bowlers[0].Id);
        total.Value.ShouldBe(YearlyEarningsTotalFactory.Create(2_500m, 300m));
    }

    [Fact(DisplayName = "Each SSN's ciphertext and hash should come from one row")]
    public async Task ReadForSendAsync_ShouldPairRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture,
            [("Ann", "Archer", "523456781", 2_500m), ("Ben", "Baker", "523456782", 2_500m)],
            ct,
            ssn => Task.FromResult("sealed-" + ssn[^1]));
        await using var db = fixture.CreateDbContext();

        // Act
        var ssns = await new TinSsnReader(db).ReadForSendAsync([bowlers[0].Id, bowlers[1].Id, BowlerId.New()], ct);

        // Assert
        ssns.Count.ShouldBe(2);
        ssns[bowlers[0].Id].Encrypted.Value.ShouldBe("sealed-1");
        ssns[bowlers[1].Id].Encrypted.Value.ShouldBe("sealed-2");
        ssns[bowlers[0].Id].Hash.ShouldNotBe(ssns[bowlers[1].Id].Hash);
    }
}