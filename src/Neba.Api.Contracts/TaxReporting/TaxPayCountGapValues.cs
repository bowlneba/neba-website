namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The names of the reasons a tournament keeps a year's pay entry count from being final, as the API sends them.
/// The API's TaxPayCountGap and the website share these.
/// </summary>
public static class TaxPayCountGapValues
{
    /// <summary>The tournament has not finished.</summary>
    public const string Unfinished = "unfinished";

    /// <summary>The tournament has no results.</summary>
    public const string NoResults = "noResults";

    // TEMPORARY: remove when registrations move to the website.
    /// <summary>A Baker has no copied entry count.</summary>
    public const string CountMissing = "countMissing";
}
