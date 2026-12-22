namespace Neba.Api.Contracts.OilPatterns;

/// <summary>Something staff should know about a saved Kegel ID.</summary>
public sealed record OilPatternKegelWarningResponse
{
    /// <summary>One of <see cref="OilPatternKegelWarningCodes"/>.</summary>
    /// <example>kegelNameMismatch</example>
    public required string Code { get; init; }

    /// <summary>Kegel's name for the pattern, on a name mismatch.</summary>
    /// <example>Dead Man's Curve V2</example>
    public string? KegelName { get; init; }
}
