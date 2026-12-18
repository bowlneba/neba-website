using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class PayAmountSourceTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static PayAmountSource Source(AppDbContext db)
        => new(db, new SsnOnFile(db), new YearlyEarningsReader(db, new SsnOnFile(db)));

    // Prizes of $1,900 each, below the seeded $2,000 threshold, so only pay can qualify.
    private Task<IReadOnlyList<SeededBowler>> SeedBowlersAsync(CancellationToken ct)
        => TaxFilingSeed.BowlersAsync(
            fixture, [("Ann", "Archer", "523456781", 1_900m), ("Ben", "Baker", "523456782", 1_900m)], ct);

    private async Task PayAsync(BowlerId bowlerId, decimal amount, CancellationToken ct, int taxYear = TaxFilingSeed.Year)
    {
        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowlerId, taxYear: taxYear, amount: amount));
        await db.SaveChangesAsync(ct);
    }

    [Theory(DisplayName = "Pay alone should decide who is at or over the threshold")]
    [InlineData("1999.99", false, TestDisplayName = "A cent under")]
    [InlineData("2000.00", true, TestDisplayName = "At the threshold")]
    public async Task ListReportableAsync_ShouldUsePayAlone(string amount, bool reportable)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedBowlersAsync(ct);
        await PayAsync(bowlers[0].Id, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var rows = await Source(db).ListReportableAsync(TaxFilingSeed.Year, ct);

        // Assert
        rows.Count.ShouldBe(reportable ? 1 : 0);

        if (reportable)
        {
            rows[0].Name.LastName.ShouldBe("Archer");
            rows[0].HasSsnOnFile.ShouldBeTrue();
            rows[0].Earnings.ShouldBe(new YearlyEarningsTotal(0m, 0m, 2_000m));
        }
    }

    [Fact(DisplayName = "A deceased payee should be left out")]
    public async Task ListAtOrOverAsync_ShouldLeaveOutDeceased()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedBowlersAsync(ct);
        await PayAsync(bowlers[0].Id, 3_000m, ct);
        await using (var change = fixture.CreateDbContext())
        {
            (await change.Bowlers.SingleAsync(b => b.Id == bowlers[0].Id, ct)).MarkDeceased();
            await change.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var amounts = await Source(db).ListAtOrOverAsync(TaxFilingSeed.Year, ct);

        // Assert
        amounts.Reportable.ShouldBeEmpty();
        amounts.LeftOut.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[0].Id);
    }

    [Fact(DisplayName = "A year without a threshold should have nobody to report")]
    public async Task ListReportableAsync_ShouldReturnNone_WithoutThreshold()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedBowlersAsync(ct);
        await PayAsync(bowlers[0].Id, 3_000m, ct, taxYear: 2030);
        await using var db = fixture.CreateDbContext();

        // Act
        var rows = await Source(db).ListReportableAsync(2030, ct);

        // Assert
        rows.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Totals should hold the year's pay whatever the amount, and omit a bowler with none")]
    public async Task ReadTotalsAsync_ShouldReadPay()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedBowlersAsync(ct);
        await PayAsync(bowlers[0].Id, 25m, ct);
        await PayAsync(bowlers[0].Id, 900m, ct, taxYear: 2025);
        await using var db = fixture.CreateDbContext();

        // Act
        var totals = await Source(db).ReadTotalsAsync(TaxFilingSeed.Year, [bowlers[0].Id, bowlers[1].Id], ct);

        // Assert
        totals.ShouldHaveSingleItem().Value.ShouldBe(new YearlyEarningsTotal(0m, 0m, 25m));
    }

    [Fact(DisplayName = "A bowler with only NEC pay should get a TIN check")]
    public async Task TinCheckCandidates_ShouldIncludePayOnlyBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedBowlersAsync(ct);
        await PayAsync(bowlers[1].Id, 2_500m, ct);
        await using (var change = fixture.CreateDbContext())
        {
            await change.BowlerTaxProfiles.ExecuteDeleteAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var candidates = await new TinCheckCandidates(TaxFilingSeed.Sources(db), db, TaxFilingSeed.Clock())
            .ListAsync(TaxFilingSeed.Year, ct);

        // Assert
        candidates.ShouldBe([bowlers[1].Id]);
    }

    [Theory(DisplayName = "A bowler should be a candidate for each form only when that form's money meets the threshold")]
    [InlineData(2_500, 2_500, true, true, TestDisplayName = "Both")]
    [InlineData(1_900, 1_900, false, false, TestDisplayName = "Neither, though the sum is over")]
    [InlineData(2_500, 100, true, false, TestDisplayName = "Prizes only")]
    [InlineData(100, 2_500, false, true, TestDisplayName = "Pay only")]
    public async Task FilingCandidates_ShouldKeepFormsApart(int prizes, int pay, bool misc, bool nec)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(fixture, [("Ann", "Archer", "523456781", prizes)], ct);
        await PayAsync(bowlers[0].Id, pay, ct);
        await using var db = fixture.CreateDbContext();
        var reader = TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object);

        // Act
        var miscRows = await reader.ReadAsync(TaxForm.Misc1099, TaxFilingSeed.Year, ct);
        var necRows = await reader.ReadAsync(TaxForm.Nec1099, TaxFilingSeed.Year, ct);

        // Assert
        miscRows.Count.ShouldBe(misc ? 1 : 0);
        necRows.Count.ShouldBe(nec ? 1 : 0);
        miscRows.ShouldAllBe(row => row.Candidate.Earnings.Total == prizes);
        necRows.ShouldAllBe(row => row.Candidate.Earnings.Total == pay);
    }

    [Fact(DisplayName = "A payee outside the United States should be left out")]
    public async Task ListAtOrOverAsync_ShouldLeaveOutForeignAddress()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedBowlersAsync(ct);
        await PayAsync(bowlers[0].Id, 3_000m, ct);
        await using (var change = fixture.CreateDbContext())
        {
            var bowler = await change.Bowlers.SingleAsync(b => b.Id == bowlers[0].Id, ct);
            bowler.ChangeAddress(AddressFactory.CreateCanadianAddress());
            await change.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var amounts = await Source(db).ListAtOrOverAsync(TaxFilingSeed.Year, ct);

        // Assert
        amounts.Reportable.ShouldBeEmpty();
        amounts.LeftOut.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[0].Id);
    }
}