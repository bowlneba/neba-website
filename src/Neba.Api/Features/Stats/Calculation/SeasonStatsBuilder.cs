using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.Calculation;

internal sealed record SeasonStatsBuild(
    IReadOnlyCollection<SeasonStatsResult> Results,
    IReadOnlyList<string> Stops,
    IReadOnlyDictionary<BowlerId, int> UnmappedBowlers,
    int SideCutRows);

/// <summary>Works out a season's stats from the sources given. Reads only.</summary>
internal sealed class SeasonStatsBuilder(AppDbContext db, ISoftwareStatsSource software)
{
    public async Task<SeasonStatsBuild> BuildAsync(Season season, StatsSources website, CancellationToken ct)
    {
        var tournaments = await db.Tournaments.AsNoTracking()
            .Include(t => t.Results)
            .Include(t => t.Squads)
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .Where(t => t.SeasonId == season.Id)
            .ToListAsync(ct);

        var websiteBowlers = await ReadParticipantsAsync(tournaments, ct);
        var old = await software.ReadAsync(season, websiteBowlers, ct);
        var stops = new List<string>();

        // Today a website bowler with no Software id is left out of stats.
        bool Counts(BowlerId id) => website.HasFlag(StatsSources.Bowlers) || old.LinkedBowlers.Contains(id);

        IReadOnlyCollection<SeasonTournament> seasonTournaments = website.HasFlag(StatsSources.Tournaments)
            ? [.. tournaments.Select(t => new SeasonTournament(t.Id, t.StartDate, t.EndDate, t.StatsEligible, t.TournamentType))]
            : old.Tournaments;

        // Website readers cover the listed tournaments the website holds; the rest keep their Software rows.
        var listed = seasonTournaments.Select(t => t.Id).ToHashSet();
        var covered = tournaments.Where(t => listed.Contains(t.Id)).ToList();

        // Today only linked tournaments give results. With website tournaments, all of them do.
        var results = tournaments
            .Where(t => website.HasFlag(StatsSources.Tournaments) || t.LegacyId is not null)
            .SelectMany(t => t.Results, (t, r) => new ResultRow(
                r.BowlerId, t.Id, r.Place, r.PrizeMoney, r.Points,
                website.HasFlag(StatsSources.NoSideCuts) ? null : old.SideCuts.GetValueOrDefault((r.BowlerId, t.Id))))
            .Where(r => Counts(r.BowlerId))
            .ToList();

        var qualifying = website.HasFlag(StatsSources.Qualifying)
            ? await QualifyingAsync(covered, listed, old.Qualifying, Counts, stops, ct)
            : old.Qualifying;

        var matchPlay = website.HasFlag(StatsSources.MatchPlay)
            ? MatchPlay(covered, listed, old.MatchPlay, Counts, stops)
            : [.. old.MatchPlay.Select(m => m.Row)];

        var participants = qualifying.Select(q => q.BowlerId)
            .Concat(matchPlay.Select(m => m.BowlerId))
            .Concat(results.Select(r => r.BowlerId))
            .Distinct()
            .ToList();
        var bowlers = website.HasFlag(StatsSources.Bowlers)
            ? await ReadBowlersAsync(participants, ct)
            : old.Bowlers;
        var memberships = await ReadMembershipsAsync(participants, ct);

        var computed = BowlerSeasonStatsCalculator.Compute(season.EndDate, new SeasonStatsInput(
            seasonTournaments, qualifying, matchPlay, results, bowlers, memberships, old.Credits, old.CupResults));

        return new SeasonStatsBuild(computed, stops, old.UnmappedBowlers, old.SideCutRows);
    }

    // Everyone the website can count, so the Software's details are read for each of them.
    private async Task<List<BowlerId>> ReadParticipantsAsync(List<Tournament> tournaments, CancellationToken ct)
    {
        var squadIds = tournaments.SelectMany(t => t.Squads).Select(s => s.Id).ToList();
        var scored = await db.SquadScores.AsNoTracking()
            .Where(s => squadIds.Contains(s.SquadId))
            .Select(s => s.BowlerId)
            .Distinct()
            .ToListAsync(ct);

        return [.. tournaments.SelectMany(t => t.Results).Select(r => r.BowlerId)
            .Concat(tournaments.SelectMany(t => t.Finalists).Select(f => f.BowlerId))
            .Concat(scored)
            .Distinct()];
    }

    private async Task<List<BowlerFacts>> ReadBowlersAsync(List<BowlerId> ids, CancellationToken ct)
    {
        var bowlers = await db.Bowlers.AsNoTracking()
            .Where(b => ids.Contains(b.Id))
            .Select(b => new { b.Id, b.Gender, b.DateOfBirth })
            .ToListAsync(ct);

        return [.. bowlers.Select(b => new BowlerFacts(b.Id, b.Gender == Gender.Female, b.DateOfBirth))];
    }

    private Task<List<MembershipRow>> ReadMembershipsAsync(List<BowlerId> ids, CancellationToken ct)
        => db.Bowlers.AsNoTracking()
            .Where(bowler => ids.Contains(bowler.Id))
            .SelectMany(bowler => bowler.Memberships.Select(
                membership => new MembershipRow(bowler.Id, membership.Type, membership.EndDate)))
            .ToListAsync(ct);

    private async Task<List<QualifyingRow>> QualifyingAsync(
        List<Tournament> covered, HashSet<TournamentId> listed, IReadOnlyCollection<QualifyingRow> old,
        Func<BowlerId, bool> counts, List<string> stops, CancellationToken ct)
    {
        // Baker: five bowlers share a game, so there is no score for each bowler.
        var scored = covered.Where(t => t.TournamentType != TournamentType.Baker).ToList();
        var scoredIds = scored.Select(t => t.Id).ToHashSet();
        var read = (await ReadQualifyingAsync(scored, ct)).Where(q => counts(q.BowlerId)).ToList();

        stops.AddRange(MissingScores(scored, read, counts));
        stops.AddRange(FewerGames(
            "qualifying", scored,
            read.Select(q => (q.BowlerId, q.TournamentId, q.Games)),
            old.Where(q => scoredIds.Contains(q.TournamentId)).Select(q => (q.BowlerId, q.TournamentId, q.Games))));

        return [.. read, .. old.Where(q => listed.Contains(q.TournamentId) && !scoredIds.Contains(q.TournamentId))];
    }

    private async Task<List<QualifyingRow>> ReadQualifyingAsync(List<Tournament> tournaments, CancellationToken ct)
    {
        var tournamentBySquad = tournaments
            .SelectMany(t => t.Squads, (t, s) => (SquadId: s.Id, TournamentId: t.Id))
            .ToDictionary(x => x.SquadId, x => x.TournamentId);
        var squadIds = tournamentBySquad.Keys.ToList();

        var blocks = await db.SquadScores.AsNoTracking()
            .Where(s => squadIds.Contains(s.SquadId))
            .GroupBy(s => new { s.SquadId, s.BowlerId })
            .Select(g => new
            {
                g.Key.SquadId,
                g.Key.BowlerId,
                Score = g.Sum(s => s.Score),
                Games = g.Count(),
                HighGame = g.Max(s => s.Score),
            })
            .ToListAsync(ct);

        return [.. blocks.Select(b => new QualifyingRow(
            b.BowlerId, tournamentBySquad[b.SquadId], b.Score, b.Games, b.HighGame))];
    }

    private static IEnumerable<string> MissingScores(
        List<Tournament> tournaments, List<QualifyingRow> qualifying, Func<BowlerId, bool> counts)
    {
        var scored = qualifying.Select(q => (q.BowlerId, q.TournamentId)).ToHashSet();

        foreach (var tournament in tournaments)
        {
            var missing = tournament.Results.Count(r => counts(r.BowlerId) && !scored.Contains((r.BowlerId, tournament.Id)));
            if (missing > 0)
            {
                yield return $"{tournament.Name}: {missing} bowlers have a result and no squad score.";
            }
        }
    }

    // A Software bowler the website does not know has a placeholder id, so they show as short here too.
    private static IEnumerable<string> FewerGames(
        string what, IReadOnlyCollection<Tournament> tournaments,
        IEnumerable<(BowlerId BowlerId, TournamentId TournamentId, int Games)> website,
        IEnumerable<(BowlerId BowlerId, TournamentId TournamentId, int Games)> old)
    {
        var held = website.GroupBy(x => (x.BowlerId, x.TournamentId)).ToDictionary(g => g.Key, g => g.Sum(x => x.Games));
        var names = tournaments.ToDictionary(t => t.Id, t => t.Name);

        return old.GroupBy(x => (x.BowlerId, x.TournamentId))
            .Where(g => held.GetValueOrDefault(g.Key) < g.Sum(x => x.Games))
            .GroupBy(g => g.Key.TournamentId)
            .Select(t => $"{names[t.Key]}: {t.Count()} bowlers have fewer {what} games on the website than in the management software.");
    }

    private static List<MatchPlayRow> MatchPlay(
        List<Tournament> covered, HashSet<TournamentId> listed, IReadOnlyCollection<SoftwareMatchPlayRow> old,
        Func<BowlerId, bool> counts, List<string> stops)
    {
        var coveredIds = covered.Select(t => t.Id).ToHashSet();
        var oldByTournament = old.ToLookup(m => m.Row.TournamentId);

        // Listed tournaments with no website record stay as they are.
        var rows = old.Where(m => listed.Contains(m.Row.TournamentId) && !coveredIds.Contains(m.Row.TournamentId))
            .Select(m => m.Row)
            .ToList();

        foreach (var tournament in covered)
        {
            var software = oldByTournament[tournament.Id].ToList();
            // The sync skips a whole tournament that has any round robin row, so the Software's rows are all there is.
            var hasRoundRobin = software.Exists(m => m.IsRoundRobin);

            if (tournament.TournamentType.TeamSize == 1 && tournament.Matches.Count > 0 && !hasRoundRobin)
            {
                var read = FromMatches(tournament).Where(m => counts(m.BowlerId)).ToList();
                stops.AddRange(FewerGames(
                    "match play", [tournament],
                    read.Select(m => (m.BowlerId, m.TournamentId, m.Games)),
                    // A forfeit (score 1) and an unscored row (0) have no game on the website.
                    software.Where(m => m.Row.Score > 1).Select(m => (m.Row.BowlerId, m.Row.TournamentId, m.Row.Games))));
                rows.AddRange(read);
            }
            else if (tournament.TournamentType.TeamSize > 1
                || !tournament.IsFinished
                || hasRoundRobin
                || software.Count == 0)
            {
                rows.AddRange(software.Select(m => m.Row));
            }
            else
            {
                stops.Add($"{tournament.Name}: match play has not reached the website.");
            }
        }

        return rows;
    }

    private static IEnumerable<MatchPlayRow> FromMatches(Tournament tournament)
    {
        var bowlerByFinalist = tournament.Finalists.ToDictionary(f => f.Id, f => f.BowlerId);

        return tournament.Matches.SelectMany(m => m.Competitors).Select(c => new MatchPlayRow(
            bowlerByFinalist[c.TournamentFinalistId],
            tournament.Id,
            c.Scores.Sum(s => s.Score),
            c.Scores.Count,
            c.Scores.Count == 0 ? 0 : c.Scores.Max(s => s.Score),
            c.Won));
    }
}