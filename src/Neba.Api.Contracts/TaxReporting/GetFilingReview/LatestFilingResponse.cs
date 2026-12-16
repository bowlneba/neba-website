namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>The newest Prepare or File.</summary>
public sealed record LatestFilingResponse
{
    /// <summary>The filing.</summary>
    /// <example>01000000000000000000000004</example>
    public required string FilingId { get; init; }

    /// <summary>What was asked.</summary>
    /// <example>file</example>
    public required string Kind { get; init; }

    /// <summary>How far it has got.</summary>
    /// <example>failed</example>
    public required string State { get; init; }

    /// <summary>Why it failed.</summary>
    /// <example>noCredit</example>
    public string? FailureCode { get; init; }
}
