using Ardalis.SmartEnum;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>How a tournament's finals are bowled.</summary>
public sealed class FinalsFormat : SmartEnum<FinalsFormat>
{
    /// <summary>Head to head matches in a bracket.</summary>
    public static readonly FinalsFormat Bracket = new(nameof(Bracket), 1);

    /// <summary>Rounds in which the lower half of the scores goes out.</summary>
    public static readonly FinalsFormat Eliminator = new(nameof(Eliminator), 2);

    private FinalsFormat(string name, int value)
        : base(name, value)
    { }
}
