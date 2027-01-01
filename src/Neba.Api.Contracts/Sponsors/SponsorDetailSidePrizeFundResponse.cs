namespace Neba.Api.Contracts.Sponsors;

/// <summary>A side prize fund the sponsor put money in.</summary>
public sealed record SponsorDetailSidePrizeFundResponse
{
    /// <summary>The tournament.</summary>
    /// <example>01JSTX1234567890ABCDEFGH2K</example>
    public required string TournamentId { get; init; }

    /// <summary>The tournament's name.</summary>
    /// <example>Spring Open</example>
    public required string TournamentName { get; init; }

    /// <summary>The first day.</summary>
    /// <example>2026-10-17</example>
    public required DateOnly StartDate { get; init; }

    /// <summary>The last day.</summary>
    /// <example>2026-10-18</example>
    public required DateOnly EndDate { get; init; }

    /// <summary>The fund.</summary>
    /// <example>Youth Prize Fund</example>
    public required string FundName { get; init; }
}
