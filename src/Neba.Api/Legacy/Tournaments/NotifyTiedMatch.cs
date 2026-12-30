using System.Globalization;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments;

internal sealed class NotifyTiedMatchJob(
    AppDbContext db, IKeyedLockProvider locks, IManualInterventionNotifier manualInterventionNotifier)
{
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(1);

    public async Task NotifyAsync(int legacyTournamentId, TiedMatch tie, CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync(SyncMatchPlaySyncJob.LockKey(legacyTournamentId), LockWait, ct)
            ?? throw new InvalidOperationException(string.Create(
                CultureInfo.InvariantCulture, $"A match play sync holds tournament {legacyTournamentId}."));

        var tournament = await db.Tournaments
            .AsNoTracking()
            .Include(t => t.Finalists).ThenInclude(f => f.Bowler)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);

        if (tournament?.FindUnscoredTie(tie) is not { } match)
        {
            return;
        }

        await manualInterventionNotifier.NotifyAsync(Alert(tournament, match), ct);
    }

    private static DiscordAlert Alert(Tournament tournament, MatchDefinition match)
    {
        var tied = MatchTie.Find(match.Competitors);
        var rows = match.Competitors
            .Where(c => tied.Contains(c.BowlerId))
            .Select((c, index) => (Competitor: c, Finalist: tournament.Finalists.Single(f => f.BowlerId == c.BowlerId), Number: index + 1))
            .ToList();

        var comments = rows.Select(r => string.Create(CultureInfo.InvariantCulture,
            $"-- {r.Number}: {r.Finalist.Bowler.Name.ToDisplayName().ReplaceLineEndings(" ")}, website {r.Competitor.BowlerId}, Software {r.Finalist.Bowler.LegacyId}, {(r.Competitor.Won ? "advanced" : "did not advance")}"));
        // <SCORE_n> is a syntax error on purpose, so the statement cannot run unfilled.
        var values = rows.Select(r => string.Create(CultureInfo.InvariantCulture, $"('{r.Finalist.Id}', <SCORE_{r.Number}>)"));
        var side = match.BracketSide is null
            ? "m.bracket_side IS NULL"
            : string.Create(CultureInfo.InvariantCulture, $"m.bracket_side = {match.BracketSide.Value}");

        var sql = string.Create(CultureInfo.InvariantCulture, $"""
            UPDATE app.match_competitors AS c SET tie_breaker_score = v.score
            FROM app.matches AS m, (VALUES {string.Join(", ", values)}) AS v(finalist_id, score)
            WHERE c.match_id = m.id AND c.finalist_id = v.finalist_id
              AND m.round = {match.Round} AND m.match_number = {match.MatchNumber} AND {side};
            """);

        return new DiscordAlert(
            DiscordAlertSeverity.Warning,
            "Match play tie: enter the tie breaker scores",
            string.Join('\n',
                "Enter each bowler's tie breaker score: their total over every roll-off round. Get it from the tournament's score sheets or the Tournament Director. If one cannot be found, do not run this.",
                "In LINQPad, open a new query, set Language to SQL and choose the production website connection. Paste the SQL and replace each `<SCORE_n>` with the score of the bowler on comment line n.",
                "Everyone marked \"advanced\" should have a higher score than everyone marked \"did not advance\".",
                string.Create(CultureInfo.InvariantCulture, $"Expect {rows.Count} rows updated. If not, check the connection and run it again, then ask a developer."),
                "```sql",
                string.Join('\n', comments),
                sql,
                "```",
                // The score is typed into the database by hand, so nothing marks the saved bracket out of date.
                "After you run it, if the tournament is completed, open Reports in its portal and choose Remake for the bracket."),
            new Dictionary<string, string>
            {
                ["Tournament"] = string.Create(CultureInfo.InvariantCulture, $"{tournament.Name}, {tournament.EndDate:MMMM d, yyyy}"),
                ["Round"] = match.BracketSide is null
                    ? string.Create(CultureInfo.InvariantCulture, $"Round of {match.Round}")
                    : string.Create(CultureInfo.InvariantCulture, $"{match.BracketSide.Name} {match.Round}"),
                ["Match"] = match.MatchNumber.ToString(CultureInfo.InvariantCulture),
                ["Tied score"] = rows[0].Competitor.Scores.Sum(s => s.Score).ToString(CultureInfo.InvariantCulture),
            });
    }
}