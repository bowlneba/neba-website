namespace Neba.Api.Features.Tournaments.ListTournamentsInSeason;

/// <summary>A side prize fund on a tournament card.</summary>
public sealed record SeasonTournamentSidePrizeFundDto
{
    /// <summary>The name.</summary>
    public required string Name { get; init; }

    /// <summary>All the money.</summary>
    public required decimal Total { get; init; }

    /// <summary>The sponsors in it.</summary>
    public required IReadOnlyCollection<string> SponsorNames { get; init; }
}
