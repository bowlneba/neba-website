namespace Neba.Api.Features.Tournaments.GetTournament;

/// <summary>A side prize fund on the tournament page.</summary>
public sealed record TournamentSidePrizeFundDto
{
    /// <summary>The name.</summary>
    public required string Name { get; init; }

    /// <summary>The youngest age that can win.</summary>
    public int? MinimumAge { get; init; }

    /// <summary>The oldest age that can win.</summary>
    public int? MaximumAge { get; init; }

    /// <summary>"Female", "Male" or null.</summary>
    public string? Gender { get; init; }

    /// <summary>All the money.</summary>
    public required decimal Total { get; init; }

    /// <summary>Where the money comes from.</summary>
    public required IReadOnlyCollection<TournamentSidePrizeFundSourceDto> Sources { get; init; }

    /// <summary>What each place pays.</summary>
    public required IReadOnlyCollection<TournamentSidePrizeFundPlaceDto> Places { get; init; }

    /// <summary>Who won; empty until saved.</summary>
    public required IReadOnlyCollection<TournamentSidePrizeFundWinnerDto> Winners { get; init; }
}
