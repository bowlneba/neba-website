namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>One bowler's registration in a squad. For staff only: it says who has not paid.</summary>
public sealed record RegistrationResponse
{
    /// <summary>The registration's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Z</example>
    public required string RegistrationId { get; init; }

    /// <summary>The bowler's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W30</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's display name.</summary>
    /// <example>Jane Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>"Reserved" (not paid) or "Paid".</summary>
    /// <example>Paid</example>
    public required string Status { get; init; }

    /// <summary>The lane the bowler starts on, or null when none is assigned.</summary>
    /// <example>5</example>
    public required int? LaneNumber { get; init; }

    /// <summary>The spot, one or two capital letters, or null when no lane is assigned.</summary>
    /// <example>A</example>
    public required string? SpotLetter { get; init; }

    /// <summary>Whether the bowler bought a membership with this registration.</summary>
    /// <example>false</example>
    public required bool BoughtMembership { get; init; }

    /// <summary>Whether this is paid and the bowler also paid for an earlier squad of the same tournament.</summary>
    /// <example>false</example>
    public required bool IsReentry { get; init; }

    /// <summary>Whether the bowler is in the NEBA Hall of Fame, in any category.</summary>
    /// <example>false</example>
    public required bool HallOfFame { get; init; }

    /// <summary>The side cut the bowler is in, or null when in none or it cannot be told.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string? SideCutId { get; init; }

    /// <summary>Whether the bowler's record lacks the birth date or gender needed to tell their side cut.</summary>
    /// <example>false</example>
    public required bool SideCutUnknown { get; init; }
}