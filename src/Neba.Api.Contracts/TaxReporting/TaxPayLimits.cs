namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Limits on what NEBA can record as paid to one person.</summary>
public static class TaxPayLimits
{
    /// <summary>The largest amount for one person and year.</summary>
    public const decimal MaxAmount = 9_999_999.99m;
}