using System.Numerics;

using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>Every word on a bracket, apart from its heading, and where in the bracket it goes.</summary>
/// <param name="Model">What to draw.</param>
/// <param name="FooterNote">What a tie's two numbers mean; null without a tie.</param>
internal sealed record BracketContent(BracketModel Model, string? FooterNote)
{
    private const string RollOffNotEntered = "Roll-off not entered";

    public static BracketContent From(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        var tree = BracketTree.From(reading, matchPlay);
        var size = (int)BitOperations.RoundUpToPowerOf2((uint)tree.FieldSize);
        var rounds = new List<BracketSlot?[]>();
        var notes = new Dictionary<(int Round, int Match), BracketMatchNote>();
        string? footer = null;

        for (var i = 0; i < tree.Rounds.Count; i++)
        {
            var slots = new BracketSlot?[size >> i];

            foreach (var match in tree.Rounds[i].Matches)
            {
                slots[2 * match.Position] = Slot(match.Top);
                slots[(2 * match.Position) + 1] = Slot(match.Bottom);

                if (match.RollOffMissing)
                {
                    notes[(i, match.Position)] = new(Note: RollOffNotEntered);
                }

                footer ??= RollOffKey(match.Top) ?? RollOffKey(match.Bottom);
            }

            rounds.Add(slots);
        }

        // The drawing needs a bye's first round line, and the line it starts from in the second.
        foreach (var (position, bye) in tree.Byes)
        {
            rounds[0][2 * position] = Slot(new BracketPlace(bye));

            if (rounds.Count > 1)
            {
                rounds[1][position] ??= Slot(new BracketPlace(bye));
            }
        }

        rounds.Add([tree.Champion is null ? null : Slot(new BracketPlace(tree.Champion))]);

        return new(new BracketModel(tree.FieldSize, rounds, notes), footer);
    }

    private static BracketSlot Slot(BracketPlace place)
    {
        if (place.Entrant is not { } entrant)
        {
            return new BracketSlot();
        }

        IReadOnlyList<string>? rollOff = entrant.RollOff is { } tied ? [.. tied.Select(name => name.LastName)] : null;

        return new BracketSlot(
            entrant.Seed,
            entrant.Name?.ToDisplayName(),
            ReportText.MatchScore(place.Result, place.Tied),
            place.Result?.Won == true,
            rollOff);
    }

    private static string? RollOffKey(BracketPlace place)
        => place is { Tied: true, Result: { Total: { } total, TieBreakerScore: { } rollOff } }
            ? ReportText.RollOffKey(total, rollOff)
            : null;
}
