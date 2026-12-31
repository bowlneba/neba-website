namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>Makes a tournament's lineage statement official.</summary>
public sealed record MakeLineageOfficialRequest
{
    /// <summary>The tournament.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string TournamentId { get; init; }

    /// <summary>Whether the saved PDF lists games by squad.</summary>
    /// <example>true</example>
    public bool IncludeSquads { get; init; }

    /// <summary>Whether the caller accepts figures that are still projected.</summary>
    /// <example>false</example>
    public bool AcceptsProjected { get; init; }
}