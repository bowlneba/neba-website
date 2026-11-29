using ErrorOr;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakeStageOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.MakeStageOfficial;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class MakeStageOfficialCommandHandlerTests(AppDbContextFixture fixture)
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

    private MakeStageOfficialCommand Command(int stageOrder, int version)
        => MakeStageOfficialCommandFactory.Create(
            seriesId: _context.SeriesId,
            stageId: _context.Scenario.Stage(stageOrder).Id,
            version: version);

    [Fact(DisplayName = "HandleAsync should lock the Series for the admin wait, read no facts, mark the Stage Official and return Updated")]
    public async Task HandleAsync_ShouldLockForAdminWait_AndMarkStageOfficial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var before = await _context.StoredAsync(ct);
        var (locks, handle) = KeyedLockDoubles.Granting(_context.SeriesId, SeriesAdvancement.AdminLockWait);
        var reader = FactsReaderDoubles.Untouched();
        var run = _context.Run(reader, locks, SeriesCache.Evicting());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(1, before.Version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        locks.Verify(l => l.TryAcquireAsync(SeriesAdvancement.LockKey(_context.SeriesId), SeriesAdvancement.AdminLockWait, It.IsAny<CancellationToken>()), Times.Once);
        handle.Verify(h => h.Dispose(), Times.Once);
        FactsReaderDoubles.VerifyReadTimes(reader, Times.Never);
        var stored = await _context.StoredAsync(ct);
        stored.Version.ShouldBe(before.Version + 1);
        var stage = stored.Stages.Single(s => s.Order == 1);
        stage.Status.ShouldBe(StageStatus.Official);
        stage.OfficialAt.ShouldNotBeNull();
        stored.Stages.Single(s => s.Order == 2).Status.ShouldBe(StageStatus.Computed);
    }

    [Fact(DisplayName = "HandleAsync should write nothing and keep Version when the Stage is already Official")]
    public async Task HandleAsync_ShouldWriteNothing_WhenStageIsAlreadyOfficial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        (await new MakeStageOfficialCommandHandler(_context.Run().Run).HandleAsync(Command(1, version), ct)).IsError.ShouldBeFalse();
        var official = await _context.StoredAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(1, official.Version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        run.Saves.Saves.ShouldBe(0);
        (await _context.StoredAsync(ct)).Version.ShouldBe(official.Version);
    }

    [Fact(DisplayName = "HandleAsync should return a Conflict naming the earlier Stage when it is not Official")]
    public async Task HandleAsync_ShouldReturnConflict_WhenEarlierStageIsNotOfficial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(2, version), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Series.Official.EarlierStageNotOfficial");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        run.Saves.Saves.ShouldBe(0);
    }

    // Computes every Stage and marks the Qualifying and Survivor Stages Official, so only the Placement Stage is left.
    private async Task ReadyPlacementAsync(CancellationToken ct)
    {
        await _context.AdvanceAllAsync(ct);
        for (var order = 1; order <= 2; order++)
        {
            var current = (await _context.StoredAsync(ct)).Version;
            (await new MakeStageOfficialCommandHandler(_context.Run().Run).HandleAsync(Command(order, current), ct)).IsError.ShouldBeFalse();

            if (order == 1)
            {
                (await _context.Run().Run.RunWithoutFactsAsync(
                    _context.SeriesId,
                    (series, _, now) => series.MakePointsListOfficial(series.Version, now),
                    SeriesAdvancement.AdminLockWait,
                    ct)).IsError.ShouldBeFalse();
            }
        }
    }

    [Fact(DisplayName = "HandleAsync should mark the Placement Stage Official, save a payout per position and clear the payout caches")]
    public async Task HandleAsync_ShouldMarkPlacementOfficialAndSavePayouts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ReadyPlacementAsync(ct);
        await _context.SetPrizeFundAsync(ct, 125m);
        var before = await _context.StoredAsync(ct);
        var cache = SeriesCache.Evicting();

        // Act
        var result = await new MakeStageOfficialCommandHandler(_context.Run(cache: cache).Run).HandleAsync(Command(3, before.Version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        stored.Stages.Single(s => s.Order == 3).Status.ShouldBe(StageStatus.Official);
        stored.Payouts.Select(p => (p.Position, p.BowlerId))
            .ShouldBe(stored.Positions.Select(p => (p.Position, p.BowlerId)), ignoreOrder: true);
        stored.Payouts.ShouldAllBe(p => p.Amount == 125m);
        SeriesCache.VerifyPayoutCachesEvictedOnce(cache, stored.SeasonId);
    }

    [Fact(DisplayName = "HandleAsync should refuse the Placement Stage when a position has no prize amount, and save neither the mark nor a payout")]
    public async Task HandleAsync_ShouldSaveNothing_WhenAmountsAreMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ReadyPlacementAsync(ct);
        var before = await _context.StoredAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(3, before.Version), ct);

        // Assert
        result.FirstError.Code.ShouldBe("Series.PrizeFund.Missing");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        run.Saves.Saves.ShouldBe(0);
        var stored = await _context.StoredAsync(ct);
        stored.Stages.Single(s => s.Order == 3).Status.ShouldBe(StageStatus.Computed);
        stored.Payouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should save neither the mark nor a payout when a job moves Version before the save")]
    public async Task HandleAsync_ShouldSaveNeither_WhenSaveConflicts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ReadyPlacementAsync(ct);
        await _context.SetPrizeFundAsync(ct);
        var before = await _context.StoredAsync(ct);
        var racing = new BeforeSaveInterceptor(token => _context.BumpVersionAsync(token));
        var run = _context.Run(cache: SeriesCache.Untouched(), interceptor: racing);

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(3, before.Version), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.ConcurrentChange);
        var stored = await _context.StoredAsync(ct);
        stored.Stages.Single(s => s.Order == 3).Status.ShouldBe(StageStatus.Computed);
        stored.Payouts.ShouldBeEmpty();
    }

    private MakeStageOfficialCommand OverrideCommand(int version, decimal amount, params string[] permissions)
        => MakeStageOfficialCommandFactory.Create(
            seriesId: _context.SeriesId,
            stageId: _context.Scenario.Stage(3).Id,
            version: version,
            amounts: [SeriesPayoutAmountDefinitionFactory.Create(2, amount)],
            callerPermissions: permissions);

    [Fact(DisplayName = "HandleAsync should return the Forbidden error, before locking, for amounts without Series.ManagePayouts")]
    public async Task HandleAsync_ShouldRefuseAmounts_WithoutManagePayouts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var run = _context.Run(locks: KeyedLockDoubles.Untouched(), cache: SeriesCache.Untouched());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run)
            .HandleAsync(OverrideCommand(0, 175m, Permissions.MakeStageOfficial.Value), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.AmountsNotAllowed);
        result.FirstError.Type.ShouldBe(ErrorType.Forbidden);
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should pay the override for the named position and the prize fund for the rest")]
    public async Task HandleAsync_ShouldPayOverride()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ReadyPlacementAsync(ct);
        await _context.SetPrizeFundAsync(ct, 200m);
        var version = (await _context.StoredAsync(ct)).Version;

        // Act
        var result = await new MakeStageOfficialCommandHandler(_context.Run().Run)
            .HandleAsync(OverrideCommand(version, 175m, Permissions.ManagePayouts.Value), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await _context.StoredAsync(ct);
        stored.Payouts.Single(p => p.Position == 2).Amount.ShouldBe(175m);
        stored.Payouts.Where(p => p.Position != 2).ShouldAllBe(p => p.Amount == 200m);
        stored.PrizeFund.ShouldAllBe(prize => prize.Amount == 200m);
    }

    [Fact(DisplayName = "HandleAsync should succeed when a cache eviction fails after the save")]
    public async Task HandleAsync_ShouldSucceed_WhenEvictionFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ReadyPlacementAsync(ct);
        await _context.SetPrizeFundAsync(ct);
        var before = await _context.StoredAsync(ct);
        var cache = SeriesCache.Evicting();
        cache.Setup(c => c.RemoveByTagAsync(It.IsAny<string>(), null, CancellationToken.None))
            .Throws(new InvalidOperationException("The cache is down."));

        // Act
        var result = await new MakeStageOfficialCommandHandler(_context.Run(cache: cache).Run).HandleAsync(Command(3, before.Version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _context.StoredAsync(ct)).Payouts.ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return the Stage-not-computed Conflict for a Pending Stage")]
    public async Task HandleAsync_ShouldReturnConflict_WhenStageIsPending()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(1, 0), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(SeriesAdvancementErrors.OfficialStageNotComputed);
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should return the version conflict and save nothing for a stale Version")]
    public async Task HandleAsync_ShouldReturnVersionConflict_WhenVersionIsStale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(Command(1, version - 1), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should return NotFound for an unknown Stage")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStageIsUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());
        var command = MakeStageOfficialCommandFactory.Create(_context.SeriesId, SeriesStageId.New(), version);

        // Act
        var result = await new MakeStageOfficialCommandHandler(run.Run).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}