using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Fines;

/// <summary>What staff enter when they give or change a fine.</summary>
public sealed record BowlerFineInput
{
    /// <summary>Which entry in the list.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string FineTemplateId { get; init; }

    /// <summary>What the bowler owes.</summary>
    /// <example>10.00</example>
    public required decimal Amount { get; init; }

    /// <summary>The squad, or none.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public string? SquadId { get; init; }

    /// <summary>What staff want to remember about it.</summary>
    /// <example>No name tag.</example>
    [PrivateData]
    public string? Note { get; init; }
}
