using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting.CheckFiledEarnings;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class CheckFiledEarningsJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly List<DiscordAlert> _alerts = [];

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    // A sent return whose amounts match the bowler's $2,500 in earnings.
    private async Task FiledAsync(CancellationToken ct, TaxForm? form = null)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);

        if (form == TaxForm.Nec1099)
        {
            await TaxFilingSeed.PayAsync(fixture, bowlers[0].Id, 2_500m, ct);
        }

        var ids = await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct, form);
        await using var db = fixture.CreateDbContext();
        var row = (await db.FindTaxReturnAsync(ids[0], ct))!;
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File, form: form);
        file.MarkAlerted(TaxFilingSeed.Now);
        db.TaxFilings.Add(file);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, TaxFilingSeed.Now);
        row.MarkFiled(TaxFilingSeed.Now);
        await db.SaveChangesAsync(ct);
    }

    private async Task EarnedAsync(decimal prizeMoney, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        await db.Set<TournamentResult>()
            .ExecuteUpdateAsync(update => update.SetProperty(result => result.PrizeMoney, prizeMoney), ct);
    }

    private async Task<TaxReturn> RunAsync(CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var clock = TaxFilingSeed.Clock();
        await new CheckFiledEarningsJobHandler(
                db, TaxFilingSeed.Lock(), TaxFilingSeed.Sources(db),
                new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, clock,
                    NullLogger<TaxFilingAlerts>.Instance),
                clock)
            .ExecuteAsync(new CheckFiledEarningsJob(), ct);

        return (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();
    }

    [Fact(DisplayName = "A return whose earnings changed should be flagged and alerted once")]
    public async Task ExecuteAsync_ShouldFlagAndAlertOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await FiledAsync(ct);
        await EarnedAsync(3_000m, ct);
        await RunAsync(ct);

        // Act
        var saved = await RunAsync(ct);

        // Assert
        saved.EarningsChangedAtUtc.ShouldNotBeNull();
        _alerts.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A side prize recorded after a return was sent should flag it")]
    public async Task ExecuteAsync_ShouldFlag_WhenSidePrizeIsAdded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await FiledAsync(ct);
        await using (var db = fixture.CreateDbContext())
        {
            var result = await db.Tournaments.AsNoTracking()
                .SelectMany(t => t.Results, (t, r) => new { t.Id, r.BowlerId })
                .FirstAsync(ct);
            db.Add(TournamentPrizeListFactory.CreateSaved(
                [SidePrizeDefinitionFactory.HighSideCut(result.BowlerId)], result.Id, highSideCutTotal: 50m));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var saved = await RunAsync(ct);

        // Assert
        saved.EarningsChangedAtUtc.ShouldNotBeNull();
    }

    [Fact(DisplayName = "A return whose earnings went back should be cleared")]
    public async Task ExecuteAsync_ShouldClear_WhenEarningsRevert()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await FiledAsync(ct);
        await EarnedAsync(3_000m, ct);
        await RunAsync(ct);
        await EarnedAsync(2_500m, ct);

        // Act
        var saved = await RunAsync(ct);

        // Assert
        saved.EarningsChangedAtUtc.ShouldBeNull();
        saved.EarningsChangedAlertedAtUtc.ShouldBeNull();
    }

    [Theory(DisplayName = "A change in pay should flag a sent 1099-NEC and leave a 1099-MISC alone")]
    [InlineData(true, true, TestDisplayName = "1099-NEC")]
    [InlineData(false, false, TestDisplayName = "1099-MISC")]
    public async Task ExecuteAsync_ShouldFlagOnlyNec_WhenPayChanges(bool nec, bool flagged)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await FiledAsync(ct, nec ? TaxForm.Nec1099 : TaxForm.Misc1099);
        await using (var db = fixture.CreateDbContext())
        {
            if (!nec)
            {
                var bowlerId = (await db.TaxReturns.AsNoTracking().SingleAsync(ct)).BowlerId;
                await TaxFilingSeed.PayAsync(fixture, bowlerId, 2_500m, ct);
            }

            await db.Database.ExecuteSqlRawAsync("UPDATE financial.tax_pay_amounts SET amount = 3000", ct);
        }

        // Act
        var saved = await RunAsync(ct);

        // Assert
        (saved.EarningsChangedAtUtc is not null).ShouldBe(flagged);
        _alerts.Count.ShouldBe(flagged ? 1 : 0);
    }
}