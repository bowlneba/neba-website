namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>What one place pays.</summary>
public sealed record SidePrizeFundPlaceResponse
{
    /// <summary>The place, from 1.</summary>
    /// <example>1</example>
    public required int Place { get; init; }

    /// <summary>The money.</summary>
    /// <example>500</example>
    public required decimal Amount { get; init; }
}
