using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One failing or warning Readiness Check. Names go in the subject and details, never in the message.</summary>
internal sealed record ReadinessCheck
{
    public required ReadinessCheckKind Kind { get; init; }

    /// <summary>The tournament or Series id the check is about; null for a year-wide check.</summary>
    public string? SubjectId { get; init; }

    public string? SubjectName { get; init; }

    public IReadOnlyCollection<ReadinessDetail> Details { get; init; } = [];

    public string Message
        => Kind.Message;

    public bool IsWarning
        => Kind.IsWarning;
}

/// <summary>One line under a check: a skipped row, a tournament date, or a Series step.</summary>
internal sealed record ReadinessDetail
{
    public int? LegacyBowlerId { get; init; }

    public BowlerId? BowlerId { get; init; }

    public string? BowlerName { get; init; }

    public PayoutStep? Step { get; init; }

    public SkippedResultReason? Reason { get; init; }

    public int? RowCount { get; init; }

    public DateOnly? Date { get; init; }

    /// <summary>A skipped row's prize money in the Software.</summary>
    public decimal? Amount { get; init; }
}
