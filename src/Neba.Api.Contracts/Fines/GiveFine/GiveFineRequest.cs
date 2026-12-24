namespace Neba.Api.Contracts.Fines.GiveFine;

/// <summary>Gives a bowler a fine.</summary>
public sealed record GiveFineRequest
{
    /// <summary>The tournament, from the route.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string TournamentId { get; init; }

    /// <summary>Who is fined.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string BowlerId { get; init; }

    /// <summary>The fine.</summary>
    public required BowlerFineInput Fine { get; init; }
}
