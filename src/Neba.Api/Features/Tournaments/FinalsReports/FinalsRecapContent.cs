using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>A bowler's line on a recap sheet.</summary>
/// <param name="Seed">Empty when there is none to print.</param>
/// <param name="Name">The bowler, or where one is still to come from.</param>
/// <param name="IsKnown">False for a place still to be written in.</param>
internal sealed record RecapLine(string Seed, string Name, bool IsKnown = true);

/// <summary>One sheet: two bowlers, cut from the page and handed to their lanes.</summary>
/// <param name="Label">The round, and the match number when there is one.</param>
/// <param name="Top">The first bowler.</param>
/// <param name="Bottom">The second.</param>
/// <param name="HasNextLine">Whether it says where the winner goes.</param>
internal sealed record RecapSheet(string Label, RecapLine Top, RecapLine Bottom, bool HasNextLine)
{
    public bool IsDetermined => Top.IsKnown && Bottom.IsKnown;
}

/// <summary>A round that recap sheets can be printed for.</summary>
/// <param name="Name">"Round of 32" or "Round 2", or "Final".</param>
/// <param name="Code">How many are left when it starts, which tells the rounds apart.</param>
/// <param name="Sheets">Every sheet of the round, with those not yet determined.</param>
internal sealed record RecapRound(string Name, int Code, IReadOnlyList<RecapSheet> Sheets)
{
    /// <summary>Only the sheets with every bowler known, unless the others are asked for.</summary>
    public IReadOnlyList<RecapSheet> Printable(bool includeUndetermined)
        => includeUndetermined ? Sheets : [.. Sheets.Where(sheet => sheet.IsDetermined)];
}

/// <summary>Every word on the finals recap sheets, round by round.</summary>
internal static class FinalsRecapContent
{
    /// <summary>One sheet for each match of a bracket.</summary>
    public static IReadOnlyList<RecapRound> Bracket(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        var tree = BracketTree.From(reading, matchPlay);
        var rounds = new List<RecapRound>();
        BracketTreeRound? earlier = null;

        foreach (var round in tree.Rounds)
        {
            var name = round.Bowlers == 2 ? "Final" : "Round of " + ReportText.Number(round.Bowlers);
            var feeders = earlier;

            var sheets = round.Matches.Select(match => new RecapSheet(
                round.Bowlers == 2 ? name : name + ", match " + ReportText.Number(match.Number),
                Line(match.Top, feeders, 2 * match.Position),
                Line(match.Bottom, feeders, (2 * match.Position) + 1),
                round.Bowlers > 2));

            rounds.Add(new(name, round.Bowlers, [.. sheets]));
            earlier = round;
        }

        return rounds;
    }

    /// <summary>
    /// Two bowlers to a sheet in seed order, those not yet determined last. An eliminator round is not made of matches,
    /// so there is no match number and no next line.
    /// </summary>
    public static IReadOnlyList<RecapRound> Eliminator(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        var eliminator = EliminatorRounds.From(reading, matchPlay);

        return
        [
            .. eliminator.Rounds.Select((round, index) =>
            {
                var places = round.IsSaved
                    ? [.. round.Places.OrderBy(place => eliminator.Order.GetValueOrDefault(place.Entrant!.Bowler!.Value))]
                    : round.Places;
                var lines = places.Select(place => Known(place.Entrant!)).ToList();

                var waiting = new RecapLine(string.Empty, "Advances from round " + ReportText.Number(index), false);
                lines.AddRange(Enumerable.Repeat(waiting, Math.Max(round.Bowlers - lines.Count, 0)));

                return new RecapRound(
                    round.Name,
                    round.Code,
                    [.. lines.Chunk(2).Where(pair => pair.Length == 2)
                        .Select(pair => new RecapSheet(round.Name, pair[0], pair[1], false))]);
            })
        ];
    }

    private static RecapLine Known(FinalsEntrant entrant)
        => new(
            entrant.Seed is { } seed ? ReportText.Number(seed) : string.Empty,
            ReportText.EntrantName(entrant),
            entrant.RollOff is null);

    // A line with nobody on it waits for the winner of the match that feeds it.
    private static RecapLine Line(BracketPlace place, BracketTreeRound? feeders, int line)
    {
        if (place.Entrant is { } entrant)
        {
            return Known(entrant);
        }

        var feeder = feeders?.Matches.FirstOrDefault(match => match.Position == line);

        return new(
            string.Empty,
            feeder is null
                ? string.Empty
                : "Winner of round of " + ReportText.Number(feeders!.Bowlers) + ", match "
                    + ReportText.Number(feeder.Number),
            false);
    }
}
