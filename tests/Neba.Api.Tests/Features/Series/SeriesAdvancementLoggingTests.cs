using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Series;

/// <summary>What a run logs about payouts, and how it reaches every Series a tournament belongs to.</summary>
[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class SeriesAdvancementLoggingTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);
    private readonly FakeLogger<SeriesAdvancement> _logger = new();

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

    private async Task PreparePlacementAsync(CancellationToken ct)
    {
        await _context.AdvanceAllAsync(ct);
        await _context.SetPrizeFundAsync(ct, 200m);
    }

    private SeriesAdvancement Advancement(Mock<IFusionCache>? cache = null)
        => _context.Harness.CreateRun(_context.Reader(), cache: cache, logger: _logger).Run;

    private IReadOnlyList<string> Messages(LogLevel level)
        => [.. _logger.Collector.GetSnapshot().Where(r => r.Level == level).Select(r => r.Message)];

    [Fact(DisplayName = "RunAsync should log the payouts it saved and later the payouts it cleared")]
    public async Task RunAsync_ShouldLogPayoutsSavedAndCleared()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await PreparePlacementAsync(ct);
        var advancement = Advancement();
        (await advancement.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, now) => series.MakeReadyStagesOfficial(now), AdvancementRunHarness.Wait, ct))
            .IsError.ShouldBeFalse();
        var placement = _context.Scenario.Stage(3).Id;

        // Act
        var result = await Advancement().RunAsync(
            _context.SeriesId,
            (series, facts, now) => series.Recompute(placement, OfficialReset.Confirmed, series.Version, facts, now),
            AdvancementRunHarness.Wait,
            ct);

        // Assert
        result.IsError.ShouldBeFalse();
        Messages(LogLevel.Information).ShouldContain(m => m.Contains("payout(s) saved", StringComparison.Ordinal));
        Messages(LogLevel.Information).ShouldContain(m => m.Contains("payout(s) cleared", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "RunAsync should keep the saved write and log an error when the payout cache eviction fails")]
    public async Task RunAsync_ShouldLogEvictionFailure()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var cache = SeriesCache.Evicting();
        cache.Setup(c => c.RemoveByTagAsync(
                It.Is<string>(tag => tag.StartsWith("neba:stats:seasons:", StringComparison.Ordinal)), null, CancellationToken.None))
            .Throws(new InvalidOperationException("cache down"));

        // Act
        var result = await Advancement(cache).RunWithoutFactsAsync(
            _context.SeriesId,
            (series, _, _) => series.SetPrizeFund([SeriesPrizeDefinitionFactory.Create(1, 100m)], series.Version),
            AdvancementRunHarness.Wait,
            ct);

        // Assert
        result.IsError.ShouldBeFalse();
        Messages(LogLevel.Error).ShouldHaveSingleItem().ShouldContain("payout cache eviction failed");
        (await _context.StoredAsync(ct)).PrizeFund.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "RunForTournamentAsync should run each Series the tournament belongs to or dates")]
    public async Task RunForTournamentAsync_ShouldRunBothSeries()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var shared = _context.Scenario.Qualifier.Id;
        await using var db = fixture.CreateDbContext();
        var other = await AdvancementRunSeed.SeedAnotherSeriesAsync(db, _context.Scenario, "Other", ct);
        await db.Series.Where(s => s.Id == other.SeriesId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.PointsListTournamentId, shared), ct);
        var seen = new List<SeriesId>();

        // Act
        await Advancement().RunForTournamentAsync(
            shared,
            (series, _, _) =>
            {
                seen.Add(series.Id);
                return AdvanceResult.None;
            },
            ct);

        // Assert
        seen.ShouldBe([_context.SeriesId, other.SeriesId], ignoreOrder: true);
    }
}