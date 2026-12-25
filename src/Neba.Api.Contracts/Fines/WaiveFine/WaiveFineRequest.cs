namespace Neba.Api.Contracts.Fines.WaiveFine;

/// <summary>Lets a bowler off a fine.</summary>
public sealed record WaiveFineRequest
{
    /// <summary>The fine, from the route.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string FineId { get; init; }

    /// <summary>The version that was read.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }

    /// <summary>Why the bowler is let off.</summary>
    public required FineWaiverInput Waiver { get; init; }
}