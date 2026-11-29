using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.SetFinaleOrder;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.SetFinaleOrder;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class SetFinaleOrderCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);
    private readonly FakeLogger<SetFinaleOrderCommandHandler> _logger = new();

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

    [Fact(DisplayName = "HandleAsync should save the finishing order of the finalists, evict no payout cache and log it")]
    public async Task HandleAsync_ShouldSaveOrder()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var before = await _context.StoredAsync(ct);
        var order = before.Positions.Where(p => p.IsFinalist == true).OrderByDescending(p => p.Position).Select(p => p.BowlerId).ToList();
        var handler = new SetFinaleOrderCommandHandler(_context.Run(cache: SeriesCache.Untouched()).Run, _logger);

        // Act
        var result = await handler.HandleAsync(
            SetFinaleOrderCommandFactory.Create(_context.SeriesId, before.Version, order), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        stored.Version.ShouldBe(before.Version + 1);
        stored.Positions.Where(p => p.FinalePosition != null).OrderBy(p => p.FinalePosition).Select(p => p.BowlerId).ShouldBe(order);
        _logger.Collector.GetSnapshot().Count.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should refuse a list that is not the current finalists and log nothing")]
    public async Task HandleAsync_ShouldRefuse_WhenNotTheFinalists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var before = await _context.StoredAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());
        var handler = new SetFinaleOrderCommandHandler(run.Run, _logger);

        // Act
        var result = await handler.HandleAsync(
            SetFinaleOrderCommandFactory.Create(
                _context.SeriesId, before.Version, [before.Positions.Single(p => p.Position == 1).BowlerId]), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.NotCurrentFinalists);
        run.Saves.Saves.ShouldBe(0);
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should reopen an Official Finale when confirmed, clear the finalist payouts, evict and log it")]
    public async Task HandleAsync_ShouldReopenAnOfficialFinale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PayPlacementAsync(ct);
        var paid = await _context.StoredAsync(ct);
        var finalists = paid.Positions.Where(p => p.IsFinalist == true).OrderBy(p => p.Position).Select(p => p.BowlerId).ToList();
        var official = _context.Harness.CreateRun(FactsReaderDoubles.Untouched());
        (await official.Run.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, _) => series.SetFinaleOrder(finalists, OfficialReset.Refuse, series.Version), AdvancementRunHarness.Wait, ct))
            .IsError.ShouldBeFalse();
        (await _context.Harness.CreateRun(FactsReaderDoubles.Untouched()).Run.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, now) => series.MakeFinaleOfficial(series.Version, now), AdvancementRunHarness.Wait, ct))
            .IsError.ShouldBeFalse();
        var before = await _context.StoredAsync(ct);
        var cache = SeriesCache.Evicting();
        var handler = new SetFinaleOrderCommandHandler(_context.Run(cache: cache).Run, _logger);
        List<Neba.Api.Features.Bowlers.Domain.BowlerId> changed = [.. finalists.AsEnumerable().Reverse()];

        // Act
        var result = await handler.HandleAsync(
            SetFinaleOrderCommandFactory.Create(_context.SeriesId, before.Version, changed, confirmChangeOfficial: true), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        stored.FinaleOfficialAt.ShouldBeNull();
        stored.Payouts.Count.ShouldBe(before.Payouts.Count - finalists.Count);
        SeriesCache.VerifyPayoutCachesEvictedOnce(cache, stored.SeasonId);
        _logger.Collector.GetSnapshot().ShouldContain(r => r.Message.Contains("reopened", StringComparison.Ordinal));
    }
}