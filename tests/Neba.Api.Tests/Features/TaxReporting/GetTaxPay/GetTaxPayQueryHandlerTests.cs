using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxPay;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxPay;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetTaxPayQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<TaxPayDto> HandleAsync(int year, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new GetTaxPayQueryHandler(
            new TaxPayReader(db), new TaxPayEntryCountReader(db), new YearlyEarningsReader(db, new SsnOnFile(db)));

        return await handler.HandleAsync(GetTaxPayQueryFactory.Create(year: year), ct);
    }

    // One singles tournament with two entries, so the year's count is 2.
    private async Task<IReadOnlyList<BowlerId>> SeedCountOfTwoAsync(CancellationToken ct)
    {
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 2, ct);
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 6, 14), ct, squads: [bowlers], type: TournamentType.Singles);

        return bowlers;
    }

    [Theory(DisplayName = "HandleAsync should mark amounts only when the current count differs from the stored one")]
    [InlineData(2, false, TestDisplayName = "Count matches")]
    [InlineData(1, true, TestDisplayName = "Count changed")]
    public async Task HandleAsync_ShouldMarkAmounts(int stored, bool marked)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedCountOfTwoAsync(ct);

        await using (var db = fixture.CreateDbContext())
        {
            db.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowlers[0], entryCountWhenSet: stored));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var dto = await HandleAsync(2026, ct);

        // Assert
        dto.HasMarkedAmounts.ShouldBe(marked);
        var amount = dto.Amounts.ShouldHaveSingleItem();
        amount.IsCountChanged.ShouldBe(marked);
        amount.BowlerId.ShouldBe(bowlers[0]);
        amount.BowlerName.ShouldNotBeNullOrWhiteSpace();
        amount.EnteredByName.ShouldBe(TaxPayAmountFactory.ValidEnteredByName);
        amount.EnteredAtUtc.ShouldBe(TaxPayAmountFactory.ValidEnteredAtUtc);
        amount.CanBeChosen.ShouldBeTrue();
        amount.ReturnStatus.ShouldBeNull();
        dto.Threshold.ShouldNotBeNull();
        dto.Completion.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should report who completed the year and when")]
    public async Task HandleAsync_ShouldReportCompletion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using (var db = fixture.CreateDbContext())
        {
            db.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: 2026));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var dto = await HandleAsync(2026, ct);

        // Assert
        dto.Completion.ShouldBe(new TaxPayCompletionDto(
            TaxPayYearFactory.ValidCompletedByName, TaxPayYearFactory.ValidCompletedAtUtc));
    }

    [Fact(DisplayName = "HandleAsync should return an empty list and no threshold for an empty year without one")]
    public async Task HandleAsync_ShouldReturnEmptyYear()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var dto = await HandleAsync(2024, ct);

        // Assert
        dto.Amounts.ShouldBeEmpty();
        dto.HasMarkedAmounts.ShouldBeFalse();
        dto.Threshold.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should order by name and carry the deceased mark and the NEC return state")]
    public async Task HandleAsync_ShouldOrderByNameAndMapReturnState()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedCountOfTwoAsync(ct);
        var prepare = TaxFilingFactory.Create(form: TaxForm.Nec1099);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File, form: TaxForm.Nec1099);
        var sent = TaxReturnFactory.CreateFiled(
            file, prepare, bowlers[0],
            TaxReturnDraftInputFactory.Create(amounts: ReturnAmountsFactory.Create(0m, pay: 2_500m)));
        sent.CheckEarnings(3_000m, TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [sent], ct);

        await using (var db = fixture.CreateDbContext())
        {
            (await db.Bowlers.SingleAsync(bowler => bowler.Id == bowlers[1], ct)).MarkDeceased();
            db.TaxPayAmounts.AddRange(
                TaxPayAmountFactory.Create(bowlerId: bowlers[0], amount: 100m),
                TaxPayAmountFactory.Create(bowlerId: bowlers[1], amount: 900m));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var dto = await HandleAsync(2026, ct);

        // Assert
        var names = dto.Amounts.Select(amount => amount.BowlerName).ToList();
        names.ShouldBe([.. names.Order(StringComparer.OrdinalIgnoreCase)]);
        var filed = dto.Amounts.Single(amount => amount.BowlerId == bowlers[0]);
        filed.ReturnStatus.ShouldBe(TaxReturnStatus.Filed.Name);
        filed.NeedsCorrection.ShouldBeTrue();
        filed.CanBeChosen.ShouldBeTrue();
        var gone = dto.Amounts.Single(amount => amount.BowlerId == bowlers[1]);
        gone.CanBeChosen.ShouldBeFalse();
        gone.ReturnStatus.ShouldBeNull();
    }
}