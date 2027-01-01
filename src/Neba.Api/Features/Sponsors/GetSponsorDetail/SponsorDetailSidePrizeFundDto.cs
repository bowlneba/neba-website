namespace Neba.Api.Features.Sponsors.GetSponsorDetail;

/// <summary>A side prize fund the sponsor put money in.</summary>
public sealed record SponsorDetailSidePrizeFundDto
{
    /// <summary>The tournament.</summary>
    public required string TournamentId { get; init; }

    /// <summary>The tournament's name.</summary>
    public required string TournamentName { get; init; }

    /// <summary>The first day.</summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>The last day.</summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>The fund.</summary>
    public required string FundName { get; init; }
}
