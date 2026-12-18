using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetTaxPay;

/// <summary>What one bowler was paid for work in the year.</summary>
public sealed record TaxPayAmountResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Smith, Pat</example>
    [PrivateData]
    public required string BowlerName { get; init; }

    /// <summary>The amount paid.</summary>
    /// <example>1500.00</example>
    [PrivateData]
    public required decimal Amount { get; init; }

    /// <summary>The year's entry count when the amount was saved.</summary>
    /// <example>640</example>
    public required int EntryCountWhenSet { get; init; }

    /// <summary>Whether the entry count has changed since.</summary>
    /// <example>false</example>
    public required bool IsCountChanged { get; init; }

    /// <summary>Who saved the amount.</summary>
    /// <example>staff@example.com</example>
    [PrivateData]
    public required string EnteredByName { get; init; }

    /// <summary>When the amount was saved.</summary>
    /// <example>2026-12-20T15:00:00+00:00</example>
    public required DateTimeOffset EnteredAtUtc { get; init; }

    /// <summary>The row version, sent back to change or remove the amount.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>Whether the bowler can be chosen for a new amount.</summary>
    /// <example>true</example>
    public required bool CanBeChosen { get; init; }

    /// <summary>The bowler's 1099-NEC status for the year (TaxReturnStatusValues), or null when there is no return.</summary>
    /// <example>filed</example>
    public string? ReturnStatus { get; init; }

    /// <summary>Whether the sent 1099-NEC no longer matches the pay.</summary>
    /// <example>false</example>
    public required bool NeedsCorrection { get; init; }
}
