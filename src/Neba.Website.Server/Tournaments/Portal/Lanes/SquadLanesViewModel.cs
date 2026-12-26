namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One squad's lane pairs and bowlers.</summary>
public sealed record SquadLanesViewModel
{
    /// <summary>The pairs in lane order, empty ones too.</summary>
    public required IReadOnlyList<LanePairViewModel> Pairs { get; init; }

    /// <summary>False when the only pairs known are those with a bowler on them.</summary>
    public required bool AllPairsKnown { get; init; }

    /// <summary>The tournament's side cuts, by priority.</summary>
    public required IReadOnlyList<SquadSideCutViewModel> SideCuts { get; init; }

    /// <summary>The bowlers with no lane, by name.</summary>
    public required IReadOnlyList<RegistrationViewModel> NoLane { get; init; }

    /// <summary>Everyone in the squad, in the order the page shows them.</summary>
    public IEnumerable<RegistrationViewModel> Registrations => Pairs.SelectMany(pair => pair.Bowlers).Concat(NoLane);
}