namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>Makes a tournament's lineage statement official.</summary>
public sealed record MakeLineageOfficialRequest
{
    /// <summary>The tournament.</summary>
    public required string TournamentId { get; init; }

    /// <summary>Whether the saved PDF lists games by squad.</summary>
    public bool IncludeSquads { get; init; }

    /// <summary>Whether the caller accepts figures that are still projected.</summary>
    public bool AcceptsProjected { get; init; }
}
