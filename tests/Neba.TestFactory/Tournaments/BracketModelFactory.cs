using System.Numerics;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;

namespace Neba.TestFactory.Tournaments;

public static class BracketModelFactory
{
    public const int ValidFieldSize = 8;

    /// <summary>A bracket played out, the higher seed winning, with a long name and a lane pair in every match.</summary>
    internal static BracketModel Create(int fieldSize = ValidFieldSize, bool played = true, bool lanes = true)
    {
        var size = (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize);
        var rounds = new List<IReadOnlyList<BracketSlot?>>();
        var notes = new Dictionary<(int Round, int Match), BracketMatchNote>();
        IReadOnlyList<BracketSlot?> current =
            [.. BracketLayout.SeedOrder(size).Select(seed => seed <= fieldSize ? Slot(seed, played) : null)];

        while (current.Count > 1)
        {
            var round = rounds.Count;
            var shown = current.ToArray();
            var next = new BracketSlot?[current.Count / 2];

            for (var match = 0; match < next.Length; match++)
            {
                var (a, b) = (shown[2 * match], shown[(2 * match) + 1]);

                if (a is null || b is null)
                {
                    next[match] = a ?? b;
                    continue;
                }

                if (lanes)
                {
                    notes[(round, match)] = new("Lanes 39-40", match == 0 && played ? "Roll-off not entered" : null);
                }

                if (!played)
                {
                    next[match] = new BracketSlot();
                    continue;
                }

                var winner = a.Seed < b.Seed ? 2 * match : (2 * match) + 1;
                shown[winner] = shown[winner]! with { Won = true };
                next[match] = shown[winner]! with { Won = false, Score = "279" };
            }

            rounds.Add(shown);
            current = next;
        }

        rounds.Add(current);

        return new BracketModel(fieldSize, rounds, notes);
    }

    private static BracketSlot Slot(int seed, bool played)
    {
        var (first, last) = FinalsCutReadingFactory.NameOf(seed);

        return new BracketSlot(seed, first + " " + last, played ? "235-40" : string.Empty);
    }

    internal static BracketModel Bogus(int? seed = null)
        => Create(new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) }.Random.Int(2, 64));
}
