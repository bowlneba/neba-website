using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetTaxPay;

/// <summary>A tax year's pay amounts and whether pay is complete.</summary>
public sealed record TaxPayResponse
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The year's 1099 threshold, or null when none is set.</summary>
    /// <example>2000</example>
    public decimal? Threshold { get; init; }

    /// <summary>Whether the year's pay is marked complete.</summary>
    /// <example>false</example>
    public required bool IsComplete { get; init; }

    /// <summary>Who marked it complete.</summary>
    /// <example>staff@example.com</example>
    [PrivateData]
    public string? CompletedByName { get; init; }

    /// <summary>When it was marked complete.</summary>
    /// <example>2027-01-05T15:00:00+00:00</example>
    public DateTimeOffset? CompletedAtUtc { get; init; }

    /// <summary>Whether the entry count changed since any amount was saved.</summary>
    /// <example>false</example>
    public required bool HasMarkedAmounts { get; init; }

    /// <summary>The amounts, by bowler name.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<TaxPayAmountResponse> Amounts { get; init; }
}