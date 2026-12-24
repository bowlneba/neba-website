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

    /// <summary>When and where it was paid.</summary>
    public required FinePaymentInput Payment { get; init; }
}