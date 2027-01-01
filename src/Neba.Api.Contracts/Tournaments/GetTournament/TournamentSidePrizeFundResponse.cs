using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.Api.Contracts.Tournaments.GetTournament;

/// <summary>A side prize fund on the tournament page.</summary>
public sealed record TournamentSidePrizeFundResponse
{
    /// <summary>The name.</summary>
    /// <example>Youth Prize Fund</example>
    public required string Name { get; init; }

    /// <summary>The youngest age that can win.</summary>
    /// <example>50</example>
    public int? MinimumAge { get; init; }

    /// <summary>The oldest age that can win.</summary>
    /// <example>17</example>
    public int? MaximumAge { get; init; }

    /// <summary>"Female", "Male" or null.</summary>
    /// <example>Female</example>
    public string? Gender { get; init; }

    /// <summary>All the money.</summary>
    /// <example>600</example>
    public required decimal Total { get; init; }

    /// <summary>Where the money comes from.</summary>
    public required IReadOnlyCollection<TournamentSidePrizeFundSourceResponse> Sources { get; init; }

    /// <summary>What each place pays.</summary>
    public required IReadOnlyCollection<SidePrizeFundPlaceResponse> Places { get; init; }

    /// <summary>Who won; empty until saved.</summary>
    public required IReadOnlyCollection<TournamentSidePrizeFundWinnerResponse> Winners { get; init; }
}
