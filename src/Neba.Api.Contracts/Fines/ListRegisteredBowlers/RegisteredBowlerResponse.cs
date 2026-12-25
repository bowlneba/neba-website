using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Fines.ListRegisteredBowlers;

/// <summary>A bowler registered at a tournament, to pick from.</summary>
public sealed record RegisteredBowlerResponse
{
    /// <summary>The bowler's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string BowlerId { get; init; }

    /// <summary>The last name first.</summary>
    /// <example>Pell, Marcus</example>
    [PersonalData]
    public required string BowlerName { get; init; }

    /// <summary>Tells two bowlers with one name apart.</summary>
    /// <example>1234-5678</example>
    public string? UsbcId { get; init; }
}