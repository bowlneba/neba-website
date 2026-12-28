using Ardalis.SmartEnum;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The side of a double elimination bracket. Null on a match of any other format.</summary>
public sealed class MatchBracketSide : SmartEnum<MatchBracketSide>
{
    /// <summary>Bowlers with no loss.</summary>
    public static readonly MatchBracketSide Winners = new(nameof(Winners), 1);
    /// <summary>Bowlers with one loss, and the second final.</summary>
    public static readonly MatchBracketSide Losers = new(nameof(Losers), -1);
    /// <summary>The match between the two bracket winners.</summary>
    public static readonly MatchBracketSide Final = new(nameof(Final), 0);

    private MatchBracketSide(string name, int value) : base(name, value) { }
}
