namespace Neba.Api.Contracts.Fines;

/// <summary>What staff enter when a fine is paid.</summary>
public sealed record FinePaymentInput
{
    /// <summary>The day it was paid.</summary>
    /// <example>2027-01-09</example>
    public required DateOnly PaidOn { get; init; }

    /// <summary>Where it was paid; none for a payment between tournaments.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public string? TournamentId { get; init; }

    /// <summary>The squad it was paid on; none for the finals or between tournaments.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public string? SquadId { get; init; }
}