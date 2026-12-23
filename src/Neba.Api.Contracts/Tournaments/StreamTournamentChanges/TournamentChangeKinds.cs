namespace Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

/// <summary>What a change message can be about.</summary>
public static class TournamentChangeKinds
{
    /// <summary>The lane assignments, the squads, or whether the tournament is over.</summary>
    public const string Lanes = "lanes";

    /// <summary>Every kind.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Lanes];
}
