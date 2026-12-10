namespace Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;

/// <summary>Whether a tax year is ready to file, and every check that says why not.</summary>
public sealed record TaxYearReadinessResponse
{
    /// <summary>The calendar year, in Eastern time.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>Whether the year is ready: no blocking check fails. Warnings leave it ready.</summary>
    /// <example>false</example>
    public required bool IsReady { get; init; }

    /// <summary>Every failing or warning check, sorted by kind.</summary>
    public required IReadOnlyCollection<ReadinessCheckResponse> Checks { get; init; }
}
