using System.Numerics;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The shape of a single elimination field.</summary>
internal static class BracketLayout
{
    private const int SmallestField = 2;
    private const int LargestField = 64;

    /// <summary>Also tells a round code that counts the bowlers left from the Masters and round robin codes.</summary>
    public static bool IsSupportedFieldSize(int fieldSize) => fieldSize is >= SmallestField and <= LargestField;

    public static bool HasPlayIns(int fieldSize) => !BitOperations.IsPow2(fieldSize);

    /// <summary>The field itself, or the largest power of two below it.</summary>
    public static int FirstFullRound(int fieldSize)
        => HasPlayIns(fieldSize) ? (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize) / 2 : fieldSize;

    public static int ByeCount(int fieldSize) => (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize) - fieldSize;

    public static IReadOnlyList<int> Rounds(int fieldSize)
    {
        var rounds = new List<int> { fieldSize };
        for (var next = HasPlayIns(fieldSize) ? FirstFullRound(fieldSize) : fieldSize / 2; next >= 2; next /= 2)
        {
            rounds.Add(next);
        }

        return rounds;
    }

    public static int BowlersInRound(int round, int fieldSize)
        => round == fieldSize && HasPlayIns(fieldSize) ? 2 * (fieldSize - FirstFullRound(fieldSize)) : round;

    /// <summary>Standard order: 1, 32, 16, 17 and so on. The size is a power of two.</summary>
    public static IReadOnlyList<int> SeedOrder(int size)
    {
        List<int> order = [1];
        for (var width = 2; width <= size; width *= 2)
        {
            order = [.. order.SelectMany(seed => new[] { seed, width + 1 - seed })];
        }

        return order;
    }

    /// <summary>The seeds that meet in the first round played, in bracket order.</summary>
    public static IReadOnlyList<(int Higher, int Lower)> OpeningPairs(int fieldSize)
    {
        var half = (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize) / 2;

        return [.. SeedOrder(half).Select(seed => (Higher: seed, Lower: (2 * half) + 1 - seed)).Where(pair => pair.Lower <= fieldSize)];
    }
}