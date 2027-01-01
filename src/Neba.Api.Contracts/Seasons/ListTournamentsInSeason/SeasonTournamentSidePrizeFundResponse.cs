namespace Neba.Api.Contracts.Seasons.ListTournamentsInSeason;

/// <summary>A side prize fund on a tournament card.</summary>
public sealed record SeasonTournamentSidePrizeFundResponse
{
    /// <summary>The name.</summary>
    /// <example>Youth Prize Fund</example>
    public required string Name { get; init; }

    /// <summary>All the money.</summary>
    /// <example>600</example>
    public required decimal Total { get; init; }

    /// <summary>The sponsors in it.</summary>
    public required IReadOnlyCollection<string> SponsorNames { get; init; }
}
