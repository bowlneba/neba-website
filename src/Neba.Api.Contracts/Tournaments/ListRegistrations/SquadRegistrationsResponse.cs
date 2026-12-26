namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>One squad's registrations and lane pairs.</summary>
public sealed record SquadRegistrationsResponse
{
    /// <summary>The squad's registrations in lane then spot order. Those with no lane come last, by name.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<RegistrationResponse> Registrations { get; init; }

    /// <summary>Every pair of lanes in the center, and any other pair a bowler is on, in lane order.</summary>
    /// <example>[{"firstLane":1,"maxBowlers":5}]</example>
    public required IReadOnlyCollection<LanePairResponse> LanePairs { get; init; }

    /// <summary>False when the center or its lanes are not known. The pairs are then only those with a bowler on them.</summary>
    /// <example>true</example>
    public required bool AllPairsKnown { get; init; }

    /// <summary>The tournament's side cuts, by priority then display order. Empty when it has none.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SquadSideCutResponse> SideCuts { get; init; }
}