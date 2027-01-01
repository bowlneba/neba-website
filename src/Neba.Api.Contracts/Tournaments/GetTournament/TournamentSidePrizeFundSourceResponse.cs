namespace Neba.Api.Contracts.Tournaments.GetTournament;

/// <summary>One line of a fund's money.</summary>
public sealed record TournamentSidePrizeFundSourceResponse
{
    /// <summary>The sponsor, or NEBA.</summary>
    /// <example>Acme Lanes</example>
    public required string Name { get; init; }

    /// <summary>The sponsor's page; null for NEBA.</summary>
    /// <example>acme-lanes</example>
    public string? SponsorSlug { get; init; }

    /// <summary>The sponsor's logo.</summary>
    /// <example>https://example.com/logo.png</example>
    public Uri? LogoUrl { get; init; }

    /// <summary>The money.</summary>
    /// <example>500</example>
    public required decimal Amount { get; init; }
}
