using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.EditPayouts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.EditPayouts;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class EditPayoutsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await _context.SeedAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _context.DisposeAsync();
    }

    private async Task PayPlacementAsync(CancellationToken ct)
    {
        await _context.AdvanceAllAsync(ct);
        await _context.SetPrizeFundAsync(ct, 200m);
        await _context.MakeOfficialAsync(ct);
    }

    private EditPayoutsCommand Command(int version, int position, decimal amount)
        => EditPayoutsCommandFactory.Create(
            _context.SeriesId, version, [SeriesPayoutAmountDefinitionFactory.Create(position, amount)]);

    [Fact(DisplayName = "HandleAsync should change the saved amount, keep the payee and the prize fund, and clear the payout caches")]
    public async Task HandleAsync_ShouldCorrectPayout()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var before = await _context.StoredAsync(ct);
        var payee = before.Payouts.Single(p => p.Position == 2).BowlerId;
        var cache = SeriesCache.Evicting();

        // Act
        var result = await new EditPayoutsCommandHandler(_context.Run(cache: cache).Run)
            .HandleAsync(Command(before.Version, 2, 175m), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        stored.Version.ShouldBe(before.Version + 1);
        var payout = stored.Payouts.Single(p => p.Position == 2);
        payout.Amount.ShouldBe(175m);
        payout.BowlerId.ShouldBe(payee);
        stored.PrizeFund.ShouldAllBe(prize => prize.Amount == 200m);
        SeriesCache.VerifyPayoutCachesEvictedOnce(cache, stored.SeasonId);
    }

    [Fact(DisplayName = "HandleAsync should write nothing for the amount already saved, even with a stale Version")]
    public async Task HandleAsync_ShouldWriteNothing_WhenAmountIsSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new EditPayoutsCommandHandler(run.Run).HandleAsync(Command(0, 2, 200m), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should return the not-paid Conflict for a position with no payout")]
    public async Task HandleAsync_ShouldReturnNotPaid_WhenPositionHasNoPayout()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new EditPayoutsCommandHandler(run.Run).HandleAsync(Command(version, 150, 1m), ct);

        // Assert
        result.FirstError.Code.ShouldBe("Series.Payouts.NotPaid");
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should return the version conflict for a stale Version")]
    public async Task HandleAsync_ShouldReturnVersionConflict_WhenStale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new EditPayoutsCommandHandler(run.Run).HandleAsync(Command(0, 2, 1m), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
        run.Saves.Saves.ShouldBe(0);
    }
}
