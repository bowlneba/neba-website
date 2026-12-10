namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The filters of the yearly earnings list, as the API accepts them in the <c>filter</c> query parameter.
/// The API's YearlyEarningsFilter and the website share these.
/// </summary>
public static class YearlyEarningsFilterValues
{
    /// <summary>Every bowler with earnings in the year, left-out bowlers included. The default.</summary>
    public const string All = "all";

    /// <summary>Bowlers at or over the threshold, left-out bowlers excluded.</summary>
    public const string AtOrOver = "atOrOver";

    /// <summary>Bowlers at or over the threshold with no SSN on file, left-out bowlers excluded.</summary>
    public const string AtOrOverNoSsn = "atOrOverNoSsn";

    /// <summary>Bowlers left out of filing (deceased, or an address outside the United States).</summary>
    public const string LeftOut = "leftOut";
}
