using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

/// <summary>The amount to save.</summary>
public sealed record SetTaxPayAmountInput
{
    /// <summary>The amount paid, above zero.</summary>
    /// <example>1500.00</example>
    [PrivateData]
    public required decimal Amount { get; init; }

    /// <summary>The version from the last read. Null when no amount is expected yet.</summary>
    /// <example>1234</example>
    public uint? ExpectedVersion { get; init; }
}
