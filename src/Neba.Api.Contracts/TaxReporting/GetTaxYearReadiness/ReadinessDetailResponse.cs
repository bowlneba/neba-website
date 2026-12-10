using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;

/// <summary>One line under a readiness check.</summary>
public sealed record ReadinessDetailResponse
{
    /// <summary>The Software's bowler id of a skipped row.</summary>
    /// <example>123456</example>
    public int? LegacyBowlerId { get; init; }

    /// <summary>The website bowler the skipped row maps to, when one does.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public string? BowlerId { get; init; }

    /// <summary>The name of that bowler, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public string? BowlerName { get; init; }

    /// <summary>The Series step that is not Official: Placement or Finale.</summary>
    /// <example>Placement</example>
    public string? Step { get; init; }

    /// <summary>Why the row was skipped.</summary>
    /// <example>UnmappedBowler</example>
    [OpenApiSmartEnum("SkippedResultReason")]
    public string? Reason { get; init; }

    /// <summary>How many rows the Software held for the bowler in the tournament.</summary>
    /// <example>1</example>
    public int? RowCount { get; init; }

    /// <summary>The tournament's end date, or the date a Series step counts in.</summary>
    /// <example>2026-03-15</example>
    public DateOnly? Date { get; init; }

    /// <summary>A skipped row's prize money in the Software; null on every other line.</summary>
    /// <example>250.00</example>
    [PrivateData]
    public decimal? Amount { get; init; }
}
