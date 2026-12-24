namespace Neba.Api.Contracts.Fines.RecordFinePayment;

/// <summary>Marks a fine paid in full.</summary>
public sealed record RecordFinePaymentRequest
{
    /// <summary>The fine, from the route.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string FineId { get; init; }

    /// <summary>The version that was read.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }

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
