using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakeFinaleOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.MakeFinaleOfficial;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class MakeFinaleOfficialCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);
    private readonly FakeLogger<MakeFinaleOfficialCommandHandler> _logger = new();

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

    // Placement Official with its positions below the cut paid, and the finishing order entered.
    private async Task ReadyFinaleAsync(CancellationToken ct)
    {
        await _context.AdvanceAllAsync(ct);
        await _context.SetPrizeFundAsync(ct, 200m);
        await _context.MakeOfficialAsync(ct);
        var stored = await _context.StoredAsync(ct);
        var order = stored.Positions.Where(p => p.IsFinalist == true).OrderByDescending(p => p.Position).Select(p => p.BowlerId).ToList();
        var run = _context.Harness.CreateRun(FactsReaderDoubles.Untouched());
        (await run.Run.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, _) => series.SetFinaleOrder(order, OfficialReset.Refuse, series.Version), AdvancementRunHarness.Wait, ct))
            .IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should mark the Finale Official, pay the finalists in finishing order, clear the payout caches and log it")]
    public async Task HandleAsync_ShouldMarkOfficialAndPayFinalists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ReadyFinaleAsync(ct);
        var before = await _context.StoredAsync(ct);
        var cache = SeriesCache.Evicting();
        var handler = new MakeFinaleOfficialCommandHandler(_context.Run(cache: cache).Run, _logger);

        // Act
        var result = await handler.HandleAsync(MakeFinaleOfficialCommandFactory.Create(_context.SeriesId, before.Version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        stored.FinaleOfficialAt.ShouldBe(AdvancementRunHarness.Now);
        var champion = stored.Positions.Single(p => p.FinalePosition == 1).BowlerId;
        stored.Payouts.Single(p => p.Position == 1).BowlerId.ShouldBe(champion);
        stored.Payouts.Count.ShouldBe(before.Positions.Count);
        SeriesCache.VerifyPayoutCachesEvictedOnce(cache, stored.SeasonId);
        _logger.Collector.GetSnapshot().ShouldContain(r => r.Message.Contains("Finale marked official", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "HandleAsync should refuse a Finale with no order entered, and save nothing")]
    public async Task HandleAsync_ShouldRefuse_WithoutOrder()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        await _context.SetPrizeFundAsync(ct);
        await _context.MakeOfficialAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());
        var handler = new MakeFinaleOfficialCommandHandler(run.Run, _logger);

        // Act
        var result = await handler.HandleAsync(MakeFinaleOfficialCommandFactory.Create(_context.SeriesId, version), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.OrderNotEntered);
        run.Saves.Saves.ShouldBe(0);
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return the Forbidden error, before locking, for amounts without Series.ManagePayouts")]
    public async Task HandleAsync_ShouldRefuseAmounts_WithoutManagePayouts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var run = _context.Run(locks: KeyedLockDoubles.Untouched(), cache: SeriesCache.Untouched());
        var handler = new MakeFinaleOfficialCommandHandler(run.Run, _logger);
        var command = MakeFinaleOfficialCommandFactory.Create(
            _context.SeriesId,
            amounts: [SeriesPayoutAmountDefinitionFactory.Create()],
            callerPermissions: [Permissions.MakeStageOfficial.Value]);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.AmountsNotAllowed);
    }
}