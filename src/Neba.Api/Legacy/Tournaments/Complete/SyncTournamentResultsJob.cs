using System.Data;
using System.Globalization;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Tournaments.Complete;

// Does the actual TournamentResult population (via TournamentPlaceCalculator for any bowler
// missing a Place) - split from CompleteTournamentSyncJob so it's its own independently-retryable
// job, per the two-jobs-not-one decision (see the plan).
internal sealed class SyncTournamentResultsJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IFusionCache cache,
    IDomainEventPublisher domainEventPublisher,
    IManualInterventionNotifier manualInterventionNotifier,
    TimeProvider timeProvider,
    ILogger<SyncTournamentResultsJob> logger)
{
    public async Task SyncAsync(int legacyTournamentId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var tournament = await db.Set<Tournament>()
            .Include(t => t.Results)
            .Include(t => t.SkippedResults)
            .AsSplitQuery()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);
        if (tournament is null)
        {
            // Shouldn't happen in practice - CompleteTournamentSyncJob already confirmed the
            // tournament exists and is linked before enqueuing this job - but a job can run on
            // a different worker at a different time, so defend against it rather than assume.
            logger.LogLegacyTournamentNotSyncedForResultSync(legacyTournamentId);
            return;
        }

        // Read before the sync changes the results: a former winner's title cache needs clearing too.
        var formerWinnerIds = WinnerIds(tournament);

        var resultRows = await LoadResultRowsAsync(legacyTournamentId);
        var qualifyingRows = await LoadQualifyingRowsAsync(legacyTournamentId);

        var isTeamTournament = tournament.TournamentType.TeamSize > 1;
        var teamRosters = isTeamTournament
            ? await LoadTeamRostersAsync(legacyTournamentId)
            : TeamRosterRows.Empty;

        var (singleResultRows, duplicateBowlerIds) = SeparateDuplicateResultRows(resultRows, legacyTournamentId);

        var placeByLegacyBowlerId = TournamentPlaceCalculator.ComputePlaces(
            singleResultRows, qualifyingRows, teamRosters.Teams, teamRosters.Members, teamRosters.Squads);

        // Every row's bowler, duplicates included, so a skipped bowler's old result can be removed.
        var legacyBowlerIds = resultRows.Select(r => r.BowlerId).Distinct().ToList();
        var bowlers = await db.Bowlers
            .Where(bowler => bowler.LegacyId != null && legacyBowlerIds.Contains(bowler.LegacyId.Value))
            .Select(bowler => new { LegacyId = bowler.LegacyId!.Value, bowler.Id, bowler.DateOfBirth })
            .ToListAsync(ct);
        var bowlerIdsByLegacyId = bowlers.ToDictionary(bowler => bowler.LegacyId, bowler => bowler.Id);
        var datesOfBirth = bowlers.ToDictionary(bowler => bowler.Id, bowler => bowler.DateOfBirth);

        var skipped = AddResults(
            tournament, singleResultRows, bowlerIdsByLegacyId, datesOfBirth, placeByLegacyBowlerId, legacyTournamentId);
        skipped.AddRange(DuplicateSkips(resultRows, duplicateBowlerIds, bowlerIdsByLegacyId));

        // Replaced on every sync, so a fixed row drops off. Also removes each skipped bowler's old result.
        var replaced = tournament.ReplaceSkippedResults(skipped);
        if (replaced.IsError)
        {
            logger.LogLegacySkippedResultsNotRecorded(legacyTournamentId, replaced.FirstError.Code);
        }

        var unmappedLegacyBowlerIds = skipped
            .Where(row => row.Reason == SkippedResultReason.UnmappedBowler)
            .Select(row => row.LegacyBowlerId)
            .ToList();

        // Raised on every sync, even one that adds nothing: the re-sync is the Series' redelivery path.
        var recorded = tournament.MarkResultsRecorded(timeProvider.GetUtcNow());
        if (recorded.IsError)
        {
            logger.LogLegacyResultsNotMarkedRecorded(legacyTournamentId, recorded.FirstError.Description);
        }

        await db.SaveChangesAsync(ct);

        // EF skips SavedChanges on a save with no rows, so a re-sync that adds nothing would not reach the interceptor
        // (SyncTournamentResultsJobTests pins this). When rows were saved, the interceptor has already cleared the
        // events, so nothing publishes twice.
        domainEventPublisher.PublishAndClear(tournament);

        // Place == 1 results feed the champions list (ListChampionsQueryHandler) directly, in
        // addition to the tournament's own detail view.
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: ct);
        await cache.RemoveByTagAsync("neba:tournaments:champions", token: ct);
        await cache.RemoveByTagAsync(CacheDescriptors.HallOfFame.PointsTag, token: ct);

        // An Invitational's eligible list counts other tournaments' results, so recorded results can change it.
        await cache.RemoveByTagAsync(CacheDescriptors.Tournaments.EligibleBowlersTag, token: ct);

        // Each winner's cached title list (GetBowlerTitlesQuery) lasts days and nothing else clears it.
        foreach (var winnerId in formerWinnerIds.Union(WinnerIds(tournament)))
        {
            await cache.RemoveAsync(CacheDescriptors.Bowlers.Titles(winnerId).Key, token: ct);
        }

        // The winners are the next tournament's defending champions, which its cached list and detail show.
        await TournamentSuccessorCacheEviction.EvictAsync(db, cache, tournament.Id, ct);

        // Season stats read both the stats-eligible tournament count and these results, so they are
        // stale only once the results are written; evicting at completion would let a request
        // recache the half-updated snapshot.
        if (tournament.StatsEligible)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(tournament.SeasonId), token: ct);
        }

        // Alerts go out after the save so a retry of a failed sync does not repeat them, and a
        // webhook failure cannot block the results from being saved.
        if (duplicateBowlerIds.Count > 0)
        {
            await NotifyDuplicateResultRowsAsync(legacyTournamentId, duplicateBowlerIds, ct);
        }

        if (unmappedLegacyBowlerIds.Count > 0)
        {
            await NotifyUnmappedBowlersAsync(legacyTournamentId, isTeamTournament, unmappedLegacyBowlerIds, ct);
        }
    }

    private static List<BowlerId> WinnerIds(Tournament tournament)
        => [.. tournament.Results.Where(result => result.Place == 1).Select(result => result.BowlerId)];

    private async Task<List<LegacyResultRow>> LoadResultRowsAsync(int legacyTournamentId)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var rows = await legacyConnection.QueryAsync<LegacyResultRow>(
            """
            SELECT
                s.BowlerId,
                r.Place,
                r.Payout AS PrizeMoney,
                r.Points
            FROM
                Stats s
            INNER JOIN Stats_ResultsStats r ON s.Id = r.Id
            WHERE
                s.TournamentId = @TournamentId
            """,
            new { TournamentId = legacyTournamentId });
#pragma warning restore DAP005

        return [.. rows];
    }

    private async Task<List<LegacyQualifyingRow>> LoadQualifyingRowsAsync(int legacyTournamentId)
    {
#pragma warning disable DAP005
        var rows = await legacyConnection.QueryAsync<LegacyQualifyingRow>(
            """
            SELECT
                s.BowlerId,
                q.SquadId,
                q.Score,
                q.Games,
                q.HighGame
            FROM
                Stats s
            INNER JOIN Stats_QualifyingStats q ON s.Id = q.Id
            WHERE
                s.TournamentId = @TournamentId
            """,
            new { TournamentId = legacyTournamentId });
#pragma warning restore DAP005

        return [.. rows];
    }

    private async Task<TeamRosterRows> LoadTeamRostersAsync(int legacyTournamentId)
    {
#pragma warning disable DAP005
        // One row per roster (Teams.Id) - a bowler who partnered with different people
        // across the tournament has one Teams row per pairing, not one per bowler.
        var teams = await legacyConnection.QueryAsync<LegacyTeamRow>(
            """
            SELECT
                t.Id AS TeamId,
                t.Forfeit
            FROM
                Teams t
            WHERE
                t.TeamTournamentId = @TournamentId
            """,
            new { TournamentId = legacyTournamentId });

        var members = await legacyConnection.QueryAsync<LegacyTeamMemberRow>(
            """
            SELECT
                tm.Bowlers_Id AS BowlerId,
                tm.Teams_Id AS TeamId
            FROM
                TeamMember tm
            INNER JOIN Teams t ON t.Id = tm.Teams_Id
            WHERE
                t.TeamTournamentId = @TournamentId
            """,
            new { TournamentId = legacyTournamentId });

        // One row per (roster, squad) - a roster that re-entered the same squad grouping
        // more than once (no partner change) has more than one row here.
        var squads = await legacyConnection.QueryAsync<LegacyTeamSquadRow>(
            """
            SELECT
                st.TeamId,
                st.TeamSquadId AS SquadId,
                st.HighGame
            FROM
                Teams t
            INNER JOIN SquadTeams st ON st.TeamId = t.Id
            WHERE
                t.TeamTournamentId = @TournamentId
            """,
            new { TournamentId = legacyTournamentId });
#pragma warning restore DAP005

        return new TeamRosterRows([.. teams], [.. members], [.. squads]);
    }

    // Stats_ResultsStats is only ever meant to hold one row per BowlerId per tournament, but
    // that's convention, not a schema constraint - if it happens, treat it as a data anomaly
    // worth a human look rather than silently picking one arbitrarily. Returns the rows for
    // bowlers with exactly one result row, and the ids of bowlers with more than one.
    private (List<LegacyResultRow> SingleResultRows, List<int> DuplicateBowlerIds) SeparateDuplicateResultRows(
        List<LegacyResultRow> resultRows,
        int legacyTournamentId)
    {
        var singleResultRows = new List<LegacyResultRow>();
        var duplicateBowlerIds = new List<int>();

        foreach (var group in resultRows.GroupBy(r => r.BowlerId))
        {
            if (group.Count() == 1)
            {
                singleResultRows.Add(group.Single());
                continue;
            }

            logger.LogLegacyBowlerHasMultipleResultRows(group.Key, legacyTournamentId);
            duplicateBowlerIds.Add(group.Key);
        }

        return (singleResultRows, duplicateBowlerIds);
    }

    // One alert for the whole tournament: a post per bowler would run serially and, if one
    // failed, abort the sync and repeat the earlier posts on the Hangfire retry.
    private Task NotifyDuplicateResultRowsAsync(
        int legacyTournamentId,
        List<int> duplicateBowlerIds,
        CancellationToken ct)
    {
        var alert = new DiscordAlert(
            DiscordAlertSeverity.Warning,
            "Duplicate legacy result rows",
            "Bowlers with more than one result row for this tournament in the legacy database were left out of the results.",
            new Dictionary<string, string>
            {
                ["LegacyTournamentId"] = legacyTournamentId.ToString(CultureInfo.InvariantCulture),
                ["DuplicateBowlerCount"] = duplicateBowlerIds.Count.ToString(CultureInfo.InvariantCulture),
                ["LegacyBowlerIds"] = DiscordFieldFormatter.JoinIds(duplicateBowlerIds)
            });

        return manualInterventionNotifier.NotifyAsync(alert, ct);
    }

    // Returns the rows it could not record: bowlers with no website bowler, rows that cannot be placed, rows refused.
    private List<SkippedResultDefinition> AddResults(
        Tournament tournament,
        List<LegacyResultRow> singleResultRows,
        Dictionary<int, BowlerId> bowlerIdsByLegacyId,
        Dictionary<BowlerId, DateOnly?> datesOfBirth,
        Dictionary<int, int> placeByLegacyBowlerId,
        int legacyTournamentId)
    {
        var skipped = new List<SkippedResultDefinition>();

        foreach (var row in singleResultRows)
        {
            if (!bowlerIdsByLegacyId.TryGetValue(row.BowlerId, out var bowlerId))
            {
                logger.LogLegacyBowlerNotSyncedForResultSync(row.BowlerId, legacyTournamentId);
                skipped.Add(Skip(row, null, SkippedResultReason.UnmappedBowler));
                continue;
            }

            if (!placeByLegacyBowlerId.TryGetValue(row.BowlerId, out var place))
            {
                // No Place on the row and no qualifying row to derive one from (e.g. a
                // no-show with no qualifying stats at all) - can't be placed. Logged and
                // skipped; needs manual entry in the Software.
                logger.LogLegacyResultCannotBePlaced(row.BowlerId, legacyTournamentId);
                skipped.Add(Skip(row, bowlerId, SkippedResultReason.CannotBePlaced));
                continue;
            }

            // Upsert, not add: a re-sync must overwrite a result the Software has since corrected.
            var recorded = tournament.UpsertResult(
                bowlerId, place, row.PrizeMoney, row.Points, datesOfBirth[bowlerId], row.BowlerId);
            if (recorded.IsError)
            {
                logger.LogLegacyResultSyncSkipped(row.BowlerId, legacyTournamentId, recorded.FirstError.Description);
                // The code only: it is stored, and a description is free text.
                skipped.Add(Skip(row, bowlerId, SkippedResultReason.Rejected) with { ErrorCode = recorded.FirstError.Code });
            }
        }

        return skipped;
    }

    private static SkippedResultDefinition Skip(LegacyResultRow row, BowlerId? bowlerId, SkippedResultReason reason)
        => new()
        {
            LegacyBowlerId = row.BowlerId,
            BowlerId = bowlerId,
            Reason = reason,
            RowCount = 1,
            SoftwarePrizeMoney = row.PrizeMoney,
        };

    // One row per duplicated bowler, with every row's prize money summed.
    private static IEnumerable<SkippedResultDefinition> DuplicateSkips(
        List<LegacyResultRow> resultRows,
        List<int> duplicateBowlerIds,
        Dictionary<int, BowlerId> bowlerIdsByLegacyId)
        => resultRows
            .Where(row => duplicateBowlerIds.Contains(row.BowlerId))
            .GroupBy(row => row.BowlerId)
            .Select(group => new SkippedResultDefinition
            {
                LegacyBowlerId = group.Key,
                BowlerId = bowlerIdsByLegacyId.TryGetValue(group.Key, out var bowlerId) ? bowlerId : null,
                Reason = SkippedResultReason.DuplicateRows,
                RowCount = group.Count(),
                SoftwarePrizeMoney = group.Sum(row => row.PrizeMoney),
            });

    private Task NotifyUnmappedBowlersAsync(
        int legacyTournamentId,
        bool isTeamTournament,
        List<int> unmappedLegacyBowlerIds,
        CancellationToken ct)
    {
        var fields = new Dictionary<string, string>
        {
            ["LegacyTournamentId"] = legacyTournamentId.ToString(CultureInfo.InvariantCulture),
            ["TournamentFormat"] = isTeamTournament ? "Team" : "Individual",
            ["UnsyncedBowlerCount"] = unmappedLegacyBowlerIds.Count.ToString(CultureInfo.InvariantCulture),
            ["LegacyBowlerIds"] = DiscordFieldFormatter.JoinIds(unmappedLegacyBowlerIds)
        };

        var teamNote = isTeamTournament
            ? " An unmapped bowler is also left out of the team's merged qualifying score, which may change teammates' computed place."
            : string.Empty;

        var alert = new DiscordAlert(
            DiscordAlertSeverity.Warning,
            "Unsynced bowlers in tournament result sync",
            "Bowlers with no matching website bowler (no Bowler.LegacyId match) were left out of the results. "
            + "Their results were not saved; re-sync after the bowlers are linked." + teamNote,
            fields);

        return manualInterventionNotifier.NotifyAsync(alert, ct);
    }

    private sealed record TeamRosterRows(
        List<LegacyTeamRow> Teams,
        List<LegacyTeamMemberRow> Members,
        List<LegacyTeamSquadRow> Squads)
    {
        public static TeamRosterRows Empty => new([], [], []);
    }
}