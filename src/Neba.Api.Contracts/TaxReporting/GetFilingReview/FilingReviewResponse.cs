namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>Everything the filing page shows for one form and year.</summary>
public sealed record FilingReviewResponse
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int TaxYear { get; init; }

    /// <summary>The form.</summary>
    /// <example>1099-misc</example>
    public required string Form { get; init; }

    /// <summary>Last day to send for mailed copies, 10:00 AM Eastern.</summary>
    /// <example>2027-01-31</example>
    public required DateOnly SendBy { get; init; }

    /// <summary>The IRS filing deadline.</summary>
    /// <example>2027-03-31</example>
    public required DateOnly IrsDeadline { get; init; }

    /// <summary>The day mail is ordered for bowlers who have not consented.</summary>
    /// <example>2027-01-25</example>
    public required DateOnly AutomaticMailOn { get; init; }

    /// <summary>Whether the year is ready to file.</summary>
    /// <example>true</example>
    public required bool IsReady { get; init; }

    /// <summary>Whether the calendar allows Prepare today.</summary>
    /// <example>true</example>
    public required bool IsPrepareOpen { get; init; }

    /// <summary>Bowlers Prepare would take.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<FilingCandidateResponse> Candidates { get; init; }

    /// <summary>Bowlers who cannot be prepared.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<FilingCandidateResponse> Blocked { get; init; }

    /// <summary>Bowlers at or over the threshold who are left out.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<LeftOutBowlerResponse> LeftOut { get; init; }

    /// <summary>Each bowler's latest return.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<FilingReturnResponse> Returns { get; init; }

    /// <summary>The newest Prepare or File for this form and year, in any state.</summary>
    /// <example>null</example>
    public LatestFilingResponse? LatestFiling { get; init; }
}
