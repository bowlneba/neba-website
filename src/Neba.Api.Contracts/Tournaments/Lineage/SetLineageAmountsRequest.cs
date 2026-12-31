namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>Saves a tournament's lineage amounts.</summary>
public sealed record SetLineageAmountsRequest
{
    /// <summary>The tournament.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string TournamentId { get; init; }

    /// <summary>The amounts.</summary>
    public required LineageAmountsInput Amounts { get; init; }
}