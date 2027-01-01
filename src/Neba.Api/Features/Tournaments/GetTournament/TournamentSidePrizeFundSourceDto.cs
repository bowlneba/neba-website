namespace Neba.Api.Features.Tournaments.GetTournament;

/// <summary>One line of a fund's money.</summary>
public sealed record TournamentSidePrizeFundSourceDto
{
    /// <summary>The sponsor, or NEBA.</summary>
    public required string Name { get; init; }

    /// <summary>The sponsor's page; null for NEBA.</summary>
    public string? SponsorSlug { get; init; }

    /// <summary>The sponsor's logo.</summary>
    public Uri? LogoUrl { get; init; }

    /// <summary>The money.</summary>
    public required decimal Amount { get; init; }
}
