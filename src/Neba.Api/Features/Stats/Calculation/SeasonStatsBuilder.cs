using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.Calculation;

internal sealed record SeasonStatsBuild(
    IReadOnlyCollection<SeasonStatsResult> Results,
    IReadOnlyList<string> Stops,
    IReadOnlyDictionary<BowlerId, int> UnmappedBowlers);

/// <summary>Works out a season's stats from the website, and the Software for what it alone holds. Reads only.</summary>
internal sealed class SeasonStatsBuilder(AppDbContext db, ISoftwareStatsSource software)
{
    public async Task<SeasonStatsBuild> BuildAsync(Season season, CancellationToken ct)
    {
        var tournaments = await db.Tournaments.AsNoTracking()
            .Include(t => t.Results)
            .Include(t => t.Squads)
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            // Only a tournament bowled to its end counts, so one still being bowled, or cancelled, adds nothing.
            .Where(t => t.SeasonId == season.Id
                && (t.Status == TournamentStatus.Completed || t.Status == TournamentStatus.Truncated))
            .ToListAsync(ct);

        var sideCash = await ReadSideCashAsync(tournaments, ct);
        var websiteBowlers = await ReadParticipantsAsync(tournaments, sideCash, ct);
        var old = await software.ReadAsync(season, websiteBowlers, ct);
        var stops = new List<string>();

        IReadOnlyCollection<SeasonTournament> seasonTournaments =
            [.. tournaments.Select(t => new SeasonTournament(t.Id, t.StartDate, t.EndDate, t.StatsEligible, t.TournamentType))];
        var results = tournaments
            .SelectMany(t => t.Results, (t, r) => new ResultRow(r.BowlerId, t.Id, r.Place, r.PrizeMoney, r.Points))
            .ToList();
        var qualifying = await QualifyingAsync(tournaments, old.Qualifying, stops, ct);
        var matchPlay = MatchPlay(tournaments, old.MatchPlay, stops);

        var participants = qualifying.Select(q => q.BowlerId)
            .Concat(matchPlay.Select(m => m.BowlerId))
            .Concat(results.Select(r => r.BowlerId))
            .Concat(sideCash.Select(c => c.BowlerId))
            .Distinct()
            .ToList();
        var bowlers = await ReadBowlersAsync(participants, ct);
        var memberships = await ReadMembershipsAsync(participants, ct);

        var computed = BowlerSeasonStatsCalculator.Compute(season.EndDate, new SeasonStatsInput(
            seasonTournaments, qualifying, matchPlay, results, bowlers, memberships, old.Credits, old.CupResults, sideCash));

        return new SeasonStatsBuild(computed, stops, old.UnmappedBowlers);
    }

    // Everyone the website can count, so the Software's details are read for each of them.
    private async Task<List<BowlerId>> ReadParticipantsAsync(
        List<Tournament> tournaments, List<SideCashRow> sideCash, CancellationToken ct)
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
            // An unused entry holder may have no other row in the season.
            .Concat(sideCash.Select(c => c.BowlerId))
            .Distinct()];
    }

    private async Task<List<SideCashRow>> ReadSideCashAsync(List<Tournament> tournaments, CancellationToken ct)
    {
        var tournamentIds = tournaments.ConvertAll(t => t.Id);

        var prizes = await db.TournamentPrizeLists.AsNoTracking()
            .Where(list => tournamentIds.Contains(list.TournamentId))
            .SelectMany(list => list.SidePrizes
                .Where(prize => prize.CountsAsEarnings)
                .Select(prize => new SideCashRow(prize.BowlerId, list.TournamentId, prize.Amount!.Value)))
            .ToListAsync(ct);

        var funds = await db.SidePrizeFunds.AsNoTracking()
            .Where(fund => tournamentIds.Contains(fund.TournamentId))
            .SelectMany(fund => fund.Winners.Select(winner => new SideCashRow(winner.BowlerId, fund.TournamentId, winner.Amount)))
            .ToListAsync(ct);

        return [.. prizes, .. funds];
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
        List<Tournament> tournaments, IReadOnlyCollection<QualifyingRow> old, List<string> stops, CancellationToken ct)
    {
        // Baker: five bowlers share a game, so there is no score for each bowler. The Software's rows stand.
        var scored = tournaments.Where(t => t.TournamentType != TournamentType.Baker).ToList();
        var scoredIds = scored.Select(t => t.Id).ToHashSet();
        var bakerIds = tournaments.Where(t => t.TournamentType == TournamentType.Baker).Select(t => t.Id).ToHashSet();
        var read = await ReadQualifyingAsync(scored, ct);

        stops.AddRange(MissingScores(scored, read));
        stops.AddRange(FewerGames(
            "qualifying", scored,
            read.Select(q => (q.BowlerId, q.TournamentId, q.Games)),
            old.Where(q => scoredIds.Contains(q.TournamentId)).Select(q => (q.BowlerId, q.TournamentId, q.Games))));

        return [.. read, .. old.Where(q => bakerIds.Contains(q.TournamentId))];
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

    private static IEnumerable<string> MissingScores(List<Tournament> tournaments, List<QualifyingRow> qualifying)
    {
        var scored = qualifying.Select(q => (q.BowlerId, q.TournamentId)).ToHashSet();

        foreach (var tournament in tournaments)
        {
            var missing = tournament.Results.Count(r => !scored.Contains((r.BowlerId, tournament.Id)));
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
        List<Tournament> tournaments, IReadOnlyCollection<SoftwareMatchPlayRow> old, List<string> stops)
    {
        var oldByTournament = old.ToLookup(m => m.Row.TournamentId);
        List<MatchPlayRow> rows = [];

        foreach (var tournament in tournaments)
        {
            var software = oldByTournament[tournament.Id].ToList();
            // The sync skips a whole tournament that has any round robin row, so the Software's rows are all there is.
            var hasRoundRobin = software.Exists(m => m.IsRoundRobin);

            if (tournament.TournamentType.TeamSize == 1 && tournament.Matches.Count > 0 && !hasRoundRobin)
            {
                var read = FromMatches(tournament).ToList();
                stops.AddRange(FewerGames(
                    "match play", [tournament],
                    read.Select(m => (m.BowlerId, m.TournamentId, m.Games)),
                    // A forfeit (score 1) and an unscored row (0) have no game on the website.
                    software.Where(m => m.Row.Score > 1).Select(m => (m.Row.BowlerId, m.Row.TournamentId, m.Row.Games))));
                rows.AddRange(read);
            }
            else if (tournament.TournamentType.TeamSize > 1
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