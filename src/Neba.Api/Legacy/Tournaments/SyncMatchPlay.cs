using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Dapper;

using ErrorOr;

using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Tournaments;

internal static class SyncMatchPlayEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapSyncMatchPlay()
        {
            app.MapPost("/tournaments/match-play/sync", (
                SyncMatchPlayRequest request,
                [FromServices] IValidator<SyncMatchPlayRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<SyncMatchPlaySyncJob>(job => job.SyncAsync(request.TournamentId, false, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record SyncMatchPlayRequest(int TournamentId);

internal sealed class SyncMatchPlayRequestValidator : AbstractValidator<SyncMatchPlayRequest>
{
    public SyncMatchPlayRequestValidator()
    {
        RuleFor(request => request.TournamentId).GreaterThan(0);
    }
}

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Each parameter is a separate injected service; a wrapper would only hide the count.")]
internal sealed class SyncMatchPlaySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IKeyedLockProvider locks,
    IFusionCache cache,
    IBackgroundJobClient jobs,
    IDomainEventPublisher domainEventPublisher,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<SyncMatchPlaySyncJob> logger)
{
    private const int FirstYear = 2026;
    private const int SaveBatchSize = 50;
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RecheckDelay = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RepeatAlertInterval = TimeSpan.FromHours(6);

    // Shared with NotifyTiedMatchJob, so a notice never reads match play while a sync rewrites it.
    internal static string LockKey(int legacyTournamentId) => $"match-play:{Text(legacyTournamentId)}";

    public async Task SyncAsync(int legacyTournamentId, bool isRecheck, CancellationToken ct)
    {
        using var actor = LegacyActor.EnterActorScope();
        using var held = await locks.TryAcquireAsync(LockKey(legacyTournamentId), LockWait, ct)
            ?? throw new InvalidOperationException($"Another match play sync holds tournament {Text(legacyTournamentId)}.");

        var header = await ReadHeaderAsync(legacyTournamentId, ct);
        if (header is null || !IsSynced(header))
        {
            logger.LogMatchPlaySyncSkipped(legacyTournamentId);
            return;
        }

        var rows = await ReadRowsAsync(legacyTournamentId, ct);

        if (!await db.Tournaments.AnyAsync(t => t.LegacyId == legacyTournamentId, ct))
        {
            if (rows.Count > 0)
            {
                await FailAsync(legacyTournamentId, isRecheck, LegacyMatchPlayErrors.NotLinked, ct);
            }

            return;
        }

        var legacyBowlerIds = rows.Select(r => r.BowlerId).Distinct().ToList();
        var bowlerIds = await db.Bowlers
            .Where(b => b.LegacyId != null && legacyBowlerIds.Contains(b.LegacyId.Value))
            .ToDictionaryAsync(b => b.LegacyId!.Value, b => b.Id, ct);

        var unlinked = legacyBowlerIds.Where(id => !bowlerIds.ContainsKey(id)).ToList();
        if (unlinked.Count > 0)
        {
            await FailAsync(legacyTournamentId, isRecheck, LegacyMatchPlayErrors.BowlersNotLinked(unlinked), ct);
            return;
        }

        var build = LegacyMatchPlayBuilder.Build(header, rows, bowlerIds);
        if (build.IsError)
        {
            await FailAsync(legacyTournamentId, isRecheck, build.FirstError, ct);
            return;
        }

        await SaveAsync(legacyTournamentId, isRecheck, build.Value, ct);
    }

    private static bool IsSynced(LegacyMatchPlayHeaderRow header)
        => header is { TeamSize: null, SinglesTournamentType: not null } && header.End.Year >= FirstYear;

    private async Task SaveAsync(int legacyTournamentId, bool isRecheck, LegacyMatchPlayBuild build, CancellationToken ct)
    {
        if (build.IsRoundRobin)
        {
            await AlertOnceAsync(legacyTournamentId, "round-robin", new DiscordAlert(
                DiscordAlertSeverity.Info,
                "Match play not synced: round robin",
                "The website cannot record a round robin yet. Nothing was changed.",
                new Dictionary<string, string> { ["LegacyTournamentId"] = Text(legacyTournamentId) }), ct);
            return;
        }

        if (build.Definition is not { } definition)
        {
            logger.LogMatchPlayStillBeingEntered(legacyTournamentId);
            return;
        }

        var strategy = db.Database.CreateExecutionStrategy();
        var replaced = await strategy.ExecuteAsync(() => ReplaceAsync(legacyTournamentId, definition, ct));
        if (replaced.IsError)
        {
            await FailAsync(legacyTournamentId, isRecheck, replaced.FirstError, ct);
            return;
        }

        // Published after the commit, so the handler reads the saved matches.
        var (tournamentId, isCompleted) = replaced.Value;
        domainEventPublisher.Publish(new MatchPlayReplaced { TournamentId = tournamentId });
        domainEventPublisher.Publish(new PlacementMatchPlayReplaced { TournamentId = tournamentId });

        if (isCompleted)
        {
            domainEventPublisher.Publish(new FinalsReportsOutdated { TournamentId = tournamentId });
        }
    }

    // Each attempt starts clean, since the strategy may run it again. Leaving early rolls back.
    private async Task<ErrorOr<(TournamentId Id, bool IsCompleted)>> ReplaceAsync(int legacyTournamentId, MatchPlayDefinition definition, CancellationToken ct)
    {
        db.ChangeTracker.Clear();

        // Tie breaker scores are typed in with SQL. Reading inside a repeatable read transaction makes one
        // written after the read fail the delete and run the attempt again, instead of being lost.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);

        var tournament = await db.Tournaments
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleAsync(t => t.LegacyId == legacyTournamentId, ct);

        var checkedDefinition = tournament.CheckMatchPlay(definition);
        if (checkedDefinition.IsError)
        {
            return checkedDefinition.Errors;
        }

        var target = checkedDefinition.Value;
        var newTies = tournament.FindNewTies(target);

        while (tournament.RemoveMatchPlayRows(SaveBatchSize) > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        while (tournament.PrepareFinalists(target, SaveBatchSize) > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        var put = await PutFinalistsAsync(tournament, target, ct);
        if (put.IsError)
        {
            return put.Errors;
        }

        var added = await AddMatchesAsync(tournament, target, ct);
        if (added.IsError)
        {
            return added.Errors;
        }

        // Scheduled before the commit: once it lands, a retry finds these ties stored and would skip them.
        // Safe if it does not land, since the job checks the stored match. Waits, so a score typed wrong
        // and fixed raises nothing.
        foreach (var tie in newTies)
        {
            jobs.Schedule<NotifyTiedMatchJob>(
                job => job.NotifyAsync(legacyTournamentId, tie, CancellationToken.None), RecheckDelay);
        }

        await transaction.CommitAsync(ct);

        return (tournament.Id, tournament.Status == TournamentStatus.Completed);
    }

    private async Task<ErrorOr<Success>> PutFinalistsAsync(Tournament tournament, MatchPlayDefinition target, CancellationToken ct)
    {
        foreach (var batch in target.Finalists.Chunk(SaveBatchSize))
        {
            foreach (var finalist in batch)
            {
                var put = tournament.PutFinalist(finalist);
                if (put.IsError)
                {
                    return put.Errors;
                }
            }

            await db.SaveChangesAsync(ct);
        }

        return Result.Success;
    }

    private async Task<ErrorOr<Success>> AddMatchesAsync(Tournament tournament, MatchPlayDefinition target, CancellationToken ct)
    {
        var pending = 0;
        foreach (var match in target.Matches)
        {
            var matchId = tournament.AddMatch(match);
            if (matchId.IsError)
            {
                return matchId.Errors;
            }

            pending++;
            foreach (var competitor in match.Competitors)
            {
                var added = tournament.AddMatchCompetitor(matchId.Value, competitor);
                if (added.IsError)
                {
                    return added.Errors;
                }

                pending += added.Value;
                if (pending >= SaveBatchSize - 3)
                {
                    await db.SaveChangesAsync(ct);
                    pending = 0;
                }
            }
        }

        await db.SaveChangesAsync(ct);

        return Result.Success;
    }

    // A result being corrected passes through a broken state, so look again before telling staff.
    private async Task FailAsync(int legacyTournamentId, bool isRecheck, Error error, CancellationToken ct)
    {
        logger.LogMatchPlaySyncFailed(legacyTournamentId, error.Code);

        if (!isRecheck)
        {
            jobs.Schedule<SyncMatchPlaySyncJob>(
                job => job.SyncAsync(legacyTournamentId, true, CancellationToken.None), RecheckDelay);
            return;
        }

        var metadata = (error.Metadata ?? [])
            .ToDictionary(m => m.Key, m => Convert.ToString(m.Value, CultureInfo.InvariantCulture) ?? string.Empty);
        metadata["LegacyTournamentId"] = Text(legacyTournamentId);

        await AlertOnceAsync(legacyTournamentId, error.Code, new DiscordAlert(
            DiscordAlertSeverity.Warning,
            "Match play not synced",
            $"{error.Description} Nothing was changed. Fix the match play in the Software; the next save syncs it again.",
            metadata), ct);
    }

    // Sent inside the factory: if sending fails nothing is stored, and the retry tries again.
    private Task<bool> AlertOnceAsync(int legacyTournamentId, string problem, DiscordAlert alert, CancellationToken ct)
        => cache.GetOrSetAsync<bool>(
            $"legacy:match-play-alert:{Text(legacyTournamentId)}:{problem}",
            async (_, token) =>
            {
                await manualInterventionNotifier.NotifyAsync(alert, token);
                return true;
            },
            new FusionCacheEntryOptions(RepeatAlertInterval),
            token: ct).AsTask();

    private Task<LegacyMatchPlayHeaderRow?> ReadHeaderAsync(int legacyTournamentId, CancellationToken ct)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        return legacyConnection.QuerySingleOrDefaultAsync<LegacyMatchPlayHeaderRow>(new CommandDefinition(
            """
            SELECT t.[End], s.TournamentType AS SinglesTournamentType, s.FinalsFormat, tm.TeamSize
            FROM Tournaments t
            LEFT JOIN Tournaments_SinglesTournament s ON s.Id = t.Id
            LEFT JOIN Tournaments_TeamTournament tm ON tm.Id = t.Id
            WHERE t.Id = @Id
            """,
            new { Id = legacyTournamentId }, cancellationToken: ct));
#pragma warning restore DAP005
    }

    private async Task<List<LegacyMatchPlayRow>> ReadRowsAsync(int legacyTournamentId, CancellationToken ct)
    {
#pragma warning disable DAP005
        var rows = await legacyConnection.QueryAsync<LegacyMatchPlayRow>(new CommandDefinition(
            """
            SELECT s.Id, s.BowlerId, m.Round, m.Score, m.Games, m.HighGame, m.Winner
            FROM Stats s
            INNER JOIN Stats_MatchPlayStats m ON s.Id = m.Id
            WHERE s.TournamentId = @Id
            ORDER BY s.Id
            """,
            new { Id = legacyTournamentId }, cancellationToken: ct));
#pragma warning restore DAP005

        return [.. rows];
    }

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
}

internal static partial class SyncMatchPlaySyncJobLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Match play for legacy tournament {LegacyTournamentId} is not synced (team, before 2026, or not found).")]
    public static partial void LogMatchPlaySyncSkipped(this ILogger<SyncMatchPlaySyncJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Match play for legacy tournament {LegacyTournamentId} is still being entered; nothing saved.")]
    public static partial void LogMatchPlayStillBeingEntered(this ILogger<SyncMatchPlaySyncJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Match play sync for legacy tournament {LegacyTournamentId} failed a check ({ErrorCode}); nothing saved.")]
    public static partial void LogMatchPlaySyncFailed(this ILogger<SyncMatchPlaySyncJob> logger, int legacyTournamentId, string errorCode);
}