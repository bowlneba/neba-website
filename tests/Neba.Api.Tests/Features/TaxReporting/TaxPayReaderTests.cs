using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxPayReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Bowler> SeedBowlerAsync(CancellationToken ct, bool deceased = false)
    {
        var bowler = BowlerFactory.Create();

        if (deceased)
        {
            bowler.MarkDeceased();
        }

        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        await db.SaveChangesAsync(ct);

        return bowler;
    }

    private async Task SaveAmountsAsync(CancellationToken ct, params TaxPayAmount[] amounts)
    {
        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.AddRange(amounts);
        await db.SaveChangesAsync(ct);
    }

    private static TaxReturn NecReturn(BowlerId bowlerId, out TaxFiling prepare, out TaxFiling file)
    {
        prepare = TaxFilingFactory.Create(form: TaxForm.Nec1099);
        file = TaxFilingFactory.Create(kind: TaxFilingKind.File, form: TaxForm.Nec1099);

        return TaxReturnFactory.CreateFiled(
            file,
            prepare,
            bowlerId,
            TaxReturnDraftInputFactory.Create(amounts: ReturnAmountsFactory.Create(0m, pay: 2_500m)));
    }

    [Fact(DisplayName = "ListAsync should list the year's rows highest first, with the bowler and no return state")]
    public async Task ListAsync_ShouldListYearRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var living = await SeedBowlerAsync(ct);
        var deceased = await SeedBowlerAsync(ct, deceased: true);
        await SaveAmountsAsync(ct,
            TaxPayAmountFactory.Create(bowlerId: living.Id, amount: 100m),
            TaxPayAmountFactory.Create(bowlerId: deceased.Id, amount: 900.50m),
            TaxPayAmountFactory.Create(bowlerId: living.Id, taxYear: 2025, amount: 5_000m));
        await using var db = fixture.CreateDbContext();

        // Act
        var rows = await new TaxPayReader(db).ListAsync(2026, ct);

        // Assert
        rows.Select(row => row.Amount).ShouldBe([900.50m, 100m]);
        rows[0].IsDeceased.ShouldBeTrue();
        rows[1].IsDeceased.ShouldBeFalse();
        rows[1].Name.LastName.ShouldBe(living.Name.LastName);
        rows.ShouldAllBe(row => row.Version > 0u && row.NecStatus == null && !row.NeedsCorrection);
    }

    [Theory(DisplayName = "ListAsync should carry the 1099-NEC return's status and whether it needs a correction")]
    [InlineData(false, TestDisplayName = "Sent and unchanged")]
    [InlineData(true, TestDisplayName = "Sent and earnings changed")]
    public async Task ListAsync_ShouldCarryNecReturn(bool changed)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync(ct);
        await SaveAmountsAsync(ct, TaxPayAmountFactory.Create(bowlerId: bowler.Id));
        var row = NecReturn(bowler.Id, out var prepare, out var file);

        if (changed)
        {
            row.CheckEarnings(3_000m, TaxFilingSeed.Now);
        }

        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var rows = await new TaxPayReader(db).ListAsync(2026, ct);

        // Assert
        var found = rows.ShouldHaveSingleItem();
        found.NecStatus.ShouldBe(TaxReturnStatus.Filed);
        found.NeedsCorrection.ShouldBe(changed);
    }

    [Theory(DisplayName = "HasSentReturnAsync should be true only for a sent return of the form, bowler and year")]
    [InlineData("1099-nec", 2026, true, TestDisplayName = "The sent NEC return")]
    [InlineData("1099-misc", 2026, false, TestDisplayName = "Another form")]
    [InlineData("1099-nec", 2025, false, TestDisplayName = "Another year")]
    public async Task HasSentReturnAsync_ShouldMatchFormAndYear(string form, int year, bool expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync(ct);
        var row = NecReturn(bowler.Id, out var prepare, out var file);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var sent = await new TaxPayReader(db).HasSentReturnAsync(TaxForm.FromName(form), year, bowler.Id, ct);

        // Assert
        sent.ShouldBe(expected);
    }

    [Fact(DisplayName = "ReadYearAsync and ListEntryCountsWhenSetAsync should read only the asked year")]
    public async Task ReadYearAndCounts_ShouldReadOneYear()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync(ct);
        await SaveAmountsAsync(ct,
            TaxPayAmountFactory.Create(bowlerId: bowler.Id, entryCountWhenSet: 12),
            TaxPayAmountFactory.Create(bowlerId: bowler.Id, taxYear: 2025, entryCountWhenSet: 99));

        await using (var write = fixture.CreateDbContext())
        {
            write.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: 2025));
            await write.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        var reader = new TaxPayReader(db);

        // Act
        var open = await reader.ReadYearAsync(2026, ct);
        var complete = await reader.ReadYearAsync(2025, ct);
        var counts = await reader.ListEntryCountsWhenSetAsync(2026, ct);

        // Assert
        open.ShouldBeNull();
        complete.ShouldNotBeNull();
        counts.ShouldBe([12]);
    }

    [Theory(DisplayName = "A rejected or discarded 1099-NEC return should count as no return")]
    [InlineData(nameof(TaxReturnStatus.Rejected), TestDisplayName = "Rejected")]
    [InlineData(nameof(TaxReturnStatus.Discarded), TestDisplayName = "Discarded")]
    public async Task ListAsync_ShouldIgnoreReturn_WhenNotLive(string status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync(ct);
        await SaveAmountsAsync(ct, TaxPayAmountFactory.Create(bowlerId: bowler.Id));
        var row = NecReturn(bowler.Id, out var prepare, out var file);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        await using (var change = fixture.CreateDbContext())
        {
            var saved = await change.TaxReturns.SingleAsync(ct);
            change.Entry(saved).Property(r => r.Status).CurrentValue = TaxReturnStatus.FromName(status, ignoreCase: true);
            await change.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        var reader = new TaxPayReader(db);

        // Act
        var rows = await reader.ListAsync(2026, ct);
        var sent = await reader.HasSentReturnAsync(TaxForm.Nec1099, 2026, bowler.Id, ct);

        // Assert
        rows.ShouldHaveSingleItem().NecStatus.ShouldBeNull();
        sent.ShouldBeFalse();
    }
}