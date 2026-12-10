namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The Series payout step of a readiness detail, as the API sends it. These match the API's PayoutStep.</summary>
public static class PayoutStepValues
{
    /// <summary>The Placement Round settles the payout.</summary>
    public const string Placement = "Placement";

    /// <summary>The Finale settles the payout.</summary>
    public const string Finale = "Finale";
}