using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.ReplaceFinalist;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.ReplaceFinalist;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class ReplaceFinalistCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);
    private readonly FakeLogger<ReplaceFinalistCommandHandler> _logger = new();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await _context.SeedAsync(TestContext.Current.CancellationToken, withFinale: true);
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

    [Fact(DisplayName = "HandleAsync should swap the two bowlers, move the saved payout, clear the payout caches and log the swap")]
    public async Task HandleAsync_ShouldSwapAndMovePayout()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var before = await _context.StoredAsync(ct);
        var finalist = before.Positions.Single(p => p.Position == 4);
        var below = before.Positions.Single(p => p.Position == 5);
        var cache = SeriesCache.Evicting();
        var handler = new ReplaceFinalistCommandHandler(_context.Run(cache: cache).Run, _logger);

        // Act
        var result = await handler.HandleAsync(
            ReplaceFinalistCommandFactory.Create(_context.SeriesId, before.Version, finalist.BowlerId, below.BowlerId), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        var incoming = stored.Positions.Single(p => p.BowlerId == below.BowlerId);
        incoming.Position.ShouldBe(4);
        incoming.IsFinalist.ShouldBe(true);
        incoming.ComputedPosition.ShouldBe(5);
        var outgoing = stored.Positions.Single(p => p.BowlerId == finalist.BowlerId);
        outgoing.Position.ShouldBe(5);
        outgoing.IsFinalist.ShouldBe(false);
        stored.Payouts.Single(p => p.Position == 5).BowlerId.ShouldBe(finalist.BowlerId);
        stored.Stages.Single(s => s.Order == 3).IsStale.ShouldBeFalse();
        SeriesCache.VerifyPayoutCachesEvictedOnce(cache, stored.SeasonId);
        _logger.Collector.GetSnapshot().ShouldContain(r => r.Message.Contains("replaced by", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "HandleAsync should return the Placement-not-Official Conflict and log nothing before the Placement Round is Official")]
    public async Task HandleAsync_ShouldRefuse_BeforePlacementIsOfficial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var before = await _context.StoredAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());
        var handler = new ReplaceFinalistCommandHandler(run.Run, _logger);

        // Act
        var result = await handler.HandleAsync(
            ReplaceFinalistCommandFactory.Create(_context.SeriesId, before.Version), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.PlacementNotOfficial);
        run.Saves.Saves.ShouldBe(0);
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }
}
