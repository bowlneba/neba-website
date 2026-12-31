namespace Neba.Api.Features.Tournaments.Domain.Lineage;

/// <summary>Works out the games NEBA owes the bowling center for.</summary>
internal static class LineageCalculator
{
    public static LineageGames Calculate(LineageFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var squads = facts.Squads.Select(squad => Squad(facts, squad)).ToList();
        var (games, source, canType) = Finals(facts);

        // Said only when the finals games come from it.
        var finalists = source == LineageSource.Projected ? facts.Finals.FinalistCount : null;

        return new(squads, games, source, canType, finalists);
    }

    private static LineageSquadGames Squad(LineageFacts facts, LineageSquadFacts squad)
    {
        var started = squad.BowlingDateTimeUtc <= facts.Now;
        var entries = squad.PaidBowlers.Union(squad.Scored.Select(c => c.CompetitorId)).Count();
        var perSquad = (int?)facts.GamesPerSquad
            ?? (squad.Scored.Count > 0 ? squad.Scored.Max(c => c.Games.Count) : null);

        LineageSquadGames Row(int count, int notFinished, int? games, LineageSource source)
            => new(squad.SquadId, squad.BowlingDateTimeUtc, count, perSquad, notFinished, games, source);

        // Cut short: a squad with no scores did not bowl, so long as the website has scores for another.
        if (facts.Status == TournamentStatus.Truncated && squad.Scored.Count == 0
            && facts.Squads.Any(other => other.Scored.Count > 0))
        {
            return Row(0, 0, 0, LineageSource.Bowled);
        }

        // A Baker game is one team on one line, so it comes from entries and never from score rows.
        if (facts.TournamentType == TournamentType.Baker)
        {
            var teams = (int)Math.Ceiling(squad.PaidBowlers.Count / (decimal)facts.TournamentType.TeamSize);

            return Row(squad.PaidBowlers.Count, 0, teams * perSquad,
                started ? LineageSource.Bowled : LineageSource.Projected) with
            { Teams = teams };
        }

        // Partly imported (nobody has every game) is still projected, except when cut short: no more will be bowled.
        if (squad.Scored.Count > 0
            && (facts.Status == TournamentStatus.Truncated || squad.Scored.Any(c => c.Games.Count >= perSquad)))
        {
            var bowled = squad.Scored.Sum(c => c.Games.Count);

            return Row(entries, Math.Max((entries * perSquad!.Value) - bowled, 0), bowled, LineageSource.Bowled);
        }

        return entries == 0 && started
            ? Row(0, 0, 0, LineageSource.Bowled)
            : Row(entries, 0, entries * perSquad, LineageSource.Projected);
    }

    private static (int? Games, LineageSource Source, bool CanType) Finals(LineageFacts facts)
    {
        var finals = facts.Finals;

        // Cut short: only what was bowled counts, so nothing is projected. With none on the website (a team event, or
        // match play that never synced) a person types the number, 0 included.
        if (facts.Status == TournamentStatus.Truncated)
        {
            if (finals.BowledGames > 0 && facts.TournamentType.TeamSize == 1)
            {
                return (finals.BowledGames, LineageSource.Bowled, false);
            }

            return (facts.TypedFinalsGames,
                facts.TypedFinalsGames is null ? LineageSource.Unknown : LineageSource.Typed, true);
        }

        if (finals is { IsDecided: true, IsMissingScores: false, BowledGames: > 0 })
        {
            return (finals.BowledGames, LineageSource.Bowled, false);
        }

        var canType = finals.FinalistCount is null
            || facts.Status != TournamentStatus.Scheduled
            || (finals.IsDecided && finals.IsMissingScores);

        if (canType && facts.TypedFinalsGames is { } typed)
        {
            return (typed, LineageSource.Typed, true);
        }

        return finals.FinalistCount is { } count
            ? (Projected(facts.TournamentType, count), LineageSource.Projected, canType)
            : (null, LineageSource.Unknown, true);
    }

    // Single elimination and eliminator alike: two bowlers' games for each one who goes out.
    private static int Projected(TournamentType type, int finalists)
        => Math.Max(finalists - 1, 0) * (type == TournamentType.TournamentOfChampions ? 4 : 2);
}