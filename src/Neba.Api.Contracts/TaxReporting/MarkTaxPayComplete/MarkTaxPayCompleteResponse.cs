using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

/// <summary>The completion mark.</summary>
public sealed record MarkTaxPayCompleteResponse
{
    /// <summary>Who marked the year complete.</summary>
    /// <example>staff@example.com</example>
    [PrivateData]
    public required string CompletedByName { get; init; }

    /// <summary>When it was marked.</summary>
    /// <example>2027-01-05T15:00:00+00:00</example>
    public required DateTimeOffset CompletedAtUtc { get; init; }
}
