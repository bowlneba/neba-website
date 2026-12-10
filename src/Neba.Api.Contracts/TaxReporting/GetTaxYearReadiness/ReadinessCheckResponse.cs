using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;

/// <summary>One failing or warning check.</summary>
public sealed record ReadinessCheckResponse
{
    /// <summary>The kind of check.</summary>
    /// <example>resultsNotRecorded</example>
    [OpenApiSmartEnum("ReadinessCheckKind")]
    public required string Kind { get; init; }

    /// <summary>Whether the check blocks filing (blocking) or only asks for a review (warning).</summary>
    /// <example>blocking</example>
    public required string Severity { get; init; }

    /// <summary>What staff read. It holds no name or amount.</summary>
    /// <example>This tournament is finished, but its results are not recorded.</example>
    public required string Message { get; init; }

    /// <summary>The tournament or Series the check is about; null for a year-wide check.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public string? SubjectId { get; init; }

    /// <summary>The name of the tournament or Series.</summary>
    /// <example>Sample Open</example>
    public string? SubjectName { get; init; }

    /// <summary>The lines under the check: skipped rows, tournament dates or Series steps.</summary>
    public required IReadOnlyCollection<ReadinessDetailResponse> Details { get; init; }
}
