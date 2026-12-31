namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>Saves a tournament's lineage amounts.</summary>
public sealed record SetLineageAmountsRequest
{
    /// <summary>The tournament.</summary>
    public required string TournamentId { get; init; }

    /// <summary>The amounts.</summary>
    public required LineageAmountsInput Amounts { get; init; }
}
