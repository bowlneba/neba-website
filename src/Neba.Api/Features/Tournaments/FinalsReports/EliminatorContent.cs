using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>A bowler's line in a round, or a blank one still to be filled.</summary>
internal sealed record EliminatorRow(string Seed = "", string Name = "", string Score = "", bool Advanced = false);

/// <summary>One round of an eliminator.</summary>
/// <param name="Name">"Round 1", and so on, then "Final".</param>
/// <param name="Summary">How many bowl it and how many advance.</param>
/// <param name="Rows">In score order once bowled, in seed order before.</param>
/// <param name="CutAfter">The number of rows above the line; null until the round is bowled.</param>
/// <param name="Byes">Who skips this round; only the first has any.</param>
internal sealed record EliminatorSection(
    string Name, string Summary, IReadOnlyList<EliminatorRow> Rows, int? CutAfter = null, string? Byes = null);

/// <summary>Every word on an eliminator report, apart from its heading.</summary>
/// <param name="Sections">One for each round.</param>
/// <param name="FooterNote">What a tie's two numbers mean; null without a tie.</param>
internal sealed record EliminatorContent(IReadOnlyList<EliminatorSection> Sections, string? FooterNote)
{
    /// <summary>Builds the report from match play, and from the cut until match play has come over.</summary>
    /// <param name="reading">The calculated cut; not needed once match play has come over with its seeds.</param>
    /// <param name="matchPlay">What has come over.</param>
    public static EliminatorContent From(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        var rounds = EliminatorRounds.From(reading, matchPlay);
        string? footer = null;

        var sections = rounds.Rounds.Select((round, index) =>
        {
            var byes = index == 0 && rounds.Byes.Count > 0
                ? "Bye to round 2: " + string.Join(", ", rounds.Byes.Select(Label))
                : null;
            var summary = ReportText.Count(round.Bowlers, "bowler") + ", "
                + (round.Advancing == 1 ? "1 wins" : ReportText.Number(round.Advancing) + " advance");

            if (!round.IsSaved)
            {
                var known = round.Places.Select(place => Row(place, false)).ToList();
                known.AddRange(Enumerable.Repeat(new EliminatorRow(), Math.Max(round.Bowlers - known.Count, 0)));

                return new EliminatorSection(round.Name, summary, known, Byes: byes);
            }

            var champion = index == rounds.Rounds.Count - 1;
            var rows = round.Places.Select(place => Row(place, champion && place.Result!.Won)).ToList();

            footer ??= round.Places
                .Where(place => place is { Tied: true, Result.TieBreakerScore: not null })
                .Select(place => ReportText.RollOffKey(place.Result!.Total!.Value, place.Result.TieBreakerScore!.Value))
                .FirstOrDefault();

            return new EliminatorSection(
                round.Name, summary, rows, round.Places.Count(place => place.Result!.Won), byes);
        });

        // The footer is known only once every section has been built.
        IReadOnlyList<EliminatorSection> built = [.. sections];

        return new(built, footer);
    }

    private static string Label(FinalsEntrant entrant)
    {
        var name = ReportText.EntrantName(entrant);

        return entrant.Seed is { } seed ? ReportText.Number(seed) + " " + name : name;
    }

    private static EliminatorRow Row(BracketPlace place, bool champion)
    {
        var entrant = place.Entrant!;
        var name = ReportText.EntrantName(entrant);

        return new(
            entrant.Seed is { } seed ? ReportText.Number(seed) : string.Empty,
            champion ? name + ", champion" : name,
            ReportText.MatchScore(place.Result, place.Tied),
            place.Result?.Won == true);
    }
}
