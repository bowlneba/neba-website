using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

using ZiggyCreatures.Caching.Fusion;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Features.Series;

internal delegate ErrorOr<AdvanceResult> AdvancementOperation(SeriesAggregate series, AdvancementFacts facts, DateTimeOffset now);

/// <summary>
/// The single entry point for advancement. Every event job and every admin write runs through <c>RunAsync</c>.
/// It must be the first load of the Series in its DbContext scope.
/// </summary>
internal sealed class SeriesAdvancement(
    AppDbContext appDbContext,
    ISeriesAdvancementFactsReader factsReader,
    IKeyedLockProvider keyedLocks,
    IFusionCache cache,
    TimeProvider timeProvider,
    ILogger<SeriesAdvancement> logger)
{
    internal static readonly TimeSpan AdminLockWait = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan JobLockWait = TimeSpan.FromSeconds(60);

    /// <summary>The key every writer of a Series' advancement state locks on.</summary>
    internal static string LockKey(SeriesId seriesId) => $"series-advancement:{seriesId}";

    /// <summary>Runs the operation with the facts read for the Series.</summary>
    public Task<ErrorOr<AdvanceResult>> RunAsync(
        SeriesId seriesId, AdvancementOperation operation, TimeSpan lockWait, CancellationToken cancellationToken)
        => RunAsync(seriesId, operation, lockWait, null, cancellationToken);

    /// <summary>
    /// Runs the operation with the facts read for the Series. When <paramref name="needsRun"/> returns false for the loaded
    /// Series, the facts are not read and nothing runs.
    /// </summary>
    public Task<ErrorOr<AdvanceResult>> RunAsync(
        SeriesId seriesId,
        AdvancementOperation operation,
        TimeSpan lockWait,
        Func<SeriesAggregate, bool>? needsRun,
        CancellationToken cancellationToken)
        => RunCoreAsync(seriesId, WithFacts(operation, factsReader.ReadAsync, needsRun), lockWait, cancellationToken);

    /// <summary>Runs an operation that adds <paramref name="joining"/> to the Series, so the facts also name that bowler.</summary>
    public Task<ErrorOr<AdvanceResult>> RunForJoiningBowlerAsync(
        SeriesId seriesId, BowlerId joining, AdvancementOperation operation, TimeSpan lockWait, CancellationToken cancellationToken)
        => RunCoreAsync(
            seriesId,
            WithFacts(operation, (series, token) => factsReader.ReadAsync(series, joining, token), null),
            lockWait,
            cancellationToken);

    /// <summary>Runs an operation that reads no facts. It gets <see cref="AdvancementFacts.Empty"/>, and the reader is never called.</summary>
    public Task<ErrorOr<AdvanceResult>> RunWithoutFactsAsync(
        SeriesId seriesId, AdvancementOperation operation, TimeSpan lockWait, CancellationToken cancellationToken)
        => RunCoreAsync(
            seriesId, WithFacts(operation, (_, _) => Task.FromResult(AdvancementFacts.Empty), null), lockWait, cancellationToken);

    /// <summary>
    /// Runs an edit that makes its own checks and changes, some of them before the facts can be read. It gets the loaded
    /// Series and a way to read facts for it as it then stands. A result with <c>Changed</c> set saves.
    /// </summary>
    public Task<ErrorOr<AdvanceResult>> RunEditAsync(
        SeriesId seriesId,
        Func<SeriesAggregate, Func<Task<AdvancementFacts>>, Task<ErrorOr<AdvanceResult>>> edit,
        TimeSpan lockWait,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(edit);

        return RunCoreAsync(
            seriesId,
            (series, _) => edit(series, () => factsReader.ReadAsync(series, cancellationToken)),
            lockWait,
            cancellationToken);
    }

    private Func<SeriesAggregate, CancellationToken, Task<ErrorOr<AdvanceResult>>> WithFacts(
        AdvancementOperation operation,
        Func<SeriesAggregate, CancellationToken, Task<AdvancementFacts>> loadFacts,
        Func<SeriesAggregate, bool>? needsRun)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return async (series, cancellationToken) =>
        {
            if (needsRun is not null && !needsRun(series))
            {
                return AdvanceResult.None;
            }

            var facts = await loadFacts(series, cancellationToken);

            return operation(series, facts, timeProvider.GetUtcNow());
        };
    }

    private async Task<ErrorOr<AdvanceResult>> RunCoreAsync(
        SeriesId seriesId,
        Func<SeriesAggregate, CancellationToken, Task<ErrorOr<AdvanceResult>>> run,
        TimeSpan lockWait,
        CancellationToken cancellationToken)
    {
        using var held = await keyedLocks.TryAcquireAsync(LockKey(seriesId), lockWait, cancellationToken);
        if (held is null)
        {
            return SeriesAdvancementErrors.Busy;
        }

        // Loaded after the lock, so a run that queued behind another sees what that run saved.
        var series = await appDbContext.Series
            .Include(s => s.Stages).ThenInclude(stage => stage.SurvivorOutcomes)
            .Include(s => s.Stages).ThenInclude(stage => stage.Overrides)
            .Include(s => s.FieldEntries)
            .Include(s => s.PointsListOverrides)
            .Include(s => s.Positions)
            .Include(s => s.PrizeFund)
            .Include(s => s.Payouts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(s => s.Id == seriesId, cancellationToken);

        if (series is null)
        {
            return SeriesErrors.NotFound(seriesId);
        }

        var outcome = await run(series, cancellationToken);
        if (!outcome.IsError && outcome.Value.PlacementPlayProblem is { } problem)
        {
            return SeriesAdvancementErrors.PlacementPlayUnavailable(problem); // nothing is saved
        }

        if (outcome.IsError || !outcome.Value.Changed)
        {
            return outcome;
        }

        // One SaveChanges is one transaction: output is rebuilt or not at all.
        var saved = await SeriesConcurrency.SaveOrConflictAsync(appDbContext, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        var result = outcome.Value;

        // First, and not tied to the request: the write is already saved.
        await EvictCachesAsync(series.Id, TagsToEvict(series.SeasonId, result));

        if (!result.ComputedNothing)
        {
            logger.LogAdvancementApplied(seriesId, result.ComputedStageIds.Count, result.StaleStageIds.Count, result.Version);
        }

        if (result.PayoutsSavedCount > 0)
        {
            logger.LogPayoutsSaved(seriesId, result.PayoutsSavedCount, result.Version);
        }

        if (result.PayoutsClearedCount > 0)
        {
            logger.LogPayoutsCleared(seriesId, result.PayoutsClearedCount, result.Version);
        }

        return outcome;
    }

    // Season stats count saved payouts; a prize fund edit changes only the Series reads.
    private static List<string> TagsToEvict(SeasonId seasonId, AdvanceResult result)
    {
        List<string> tags = [];

        if (result.PayoutsOrStandingsChanged)
        {
            tags.Add(CacheDescriptors.Stats.SeasonTag(seasonId));
        }

        if (result.PayoutsOrStandingsChanged || result.PrizeFundChanged)
        {
            tags.Add(CacheDescriptors.Series.Tag);
        }

        if (result.StatusChanged)
        {
            tags.Add(CacheDescriptors.Tournaments.Tag);
        }

        return tags;
    }

    private async Task EvictCachesAsync(SeriesId seriesId, IReadOnlyList<string> tags)
    {
#pragma warning disable CA1031 // A failed eviction must not fail a saved write.
        try
        {
            foreach (var tag in tags)
            {
                await cache.RemoveByTagAsync(tag, token: CancellationToken.None);
            }
        }
        catch (Exception exception)
        {
            logger.LogCacheEvictionFailed(exception, seriesId);
        }
#pragma warning restore CA1031
    }

    /// <summary>
    /// Job entry. Finds the Series the tournament belongs to or dates the point list of (most tournaments have neither)
    /// and runs the operation on each.
    /// </summary>
    public Task RunForTournamentAsync(TournamentId tournamentId, AdvancementOperation operation, CancellationToken cancellationToken)
        => RunForTournamentAsync(tournamentId, operation, null, cancellationToken);

    /// <summary>Job entry with a pre-check: when <paramref name="needsRun"/> returns false for the Series, no facts are read.</summary>
    public async Task RunForTournamentAsync(
        TournamentId tournamentId,
        AdvancementOperation operation,
        Func<SeriesAggregate, bool>? needsRun,
        CancellationToken cancellationToken)
    {
        // One tournament can be a Stage of one Series and date the point list of another.
        var seriesIds = await appDbContext.Series.AsNoTracking()
            .Where(s => s.PointsListTournamentId == tournamentId || s.Stages.Any(stage => stage.TournamentId == tournamentId))
            .OrderBy(s => s.Id)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        foreach (var id in seriesIds)
        {
            EnsureJobSucceeded(await RunAsync(id, operation, JobLockWait, needsRun, cancellationToken));

            // Each Series must be the first load in its DbContext scope.
            if (seriesIds.Count > 1)
            {
                appDbContext.ChangeTracker.Clear();
            }
        }
    }

    /// <summary>
    /// A deleted Series is fine. Anything else throws so Hangfire retries; a rerun is idempotent, and a
    /// <c>DbUpdateConcurrencyException</c> becomes the conflict error that lands here.
    /// </summary>
    internal static void EnsureJobSucceeded(ErrorOr<AdvanceResult> result)
    {
        if (result.IsError && result.FirstError.Type != ErrorType.NotFound)
        {
            throw new InvalidOperationException(
                $"Series advancement failed: {string.Join(", ", result.Errors.Select(e => e.Code))}");
        }
    }
}

internal static partial class SeriesAdvancementLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Series {SeriesId} advancement saved: {ComputedStages} Stage(s) computed, {StaleStages} marked stale, version {Version}.")]
    public static partial void LogAdvancementApplied(
        this ILogger<SeriesAdvancement> logger, SeriesId seriesId, int computedStages, int staleStages, int version);
}