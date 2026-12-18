using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

/// <summary>The saved amount.</summary>
public sealed record SetTaxPayAmountResponse
{
    /// <summary>The amount paid.</summary>
    /// <example>1500.00</example>
    [PrivateData]
    public required decimal Amount { get; init; }

    /// <summary>The year's entry count when saved.</summary>
    /// <example>640</example>
    public required int EntryCountWhenSet { get; init; }

    /// <summary>Who saved the amount.</summary>
    /// <example>staff@example.com</example>
    [PrivateData]
    public required string EnteredByName { get; init; }

    /// <summary>When the amount was saved.</summary>
    /// <example>2026-12-20T15:00:00+00:00</example>
    public required DateTimeOffset EnteredAtUtc { get; init; }

    /// <summary>The row's new version.</summary>
    /// <example>1235</example>
    public required uint Version { get; init; }

    /// <summary>Whether saving reopened the year's pay.</summary>
    /// <example>false</example>
    public required bool YearReopened { get; init; }
}
