namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// Why a results sync left a row out, as the API sends it. The API's SkippedResultReason builds from these, and the
/// website labels readiness details by them.
/// </summary>
public static class SkippedResultReasonValues
{
    /// <summary>The Software bowler has no website bowler.</summary>
    public const string UnmappedBowler = "UnmappedBowler";

    /// <summary>The Software holds more than one result row for the bowler.</summary>
    public const string DuplicateRows = "DuplicateRows";

    /// <summary>The row has no place the website can store.</summary>
    public const string CannotBePlaced = "CannotBePlaced";

    /// <summary>The tournament refused the result.</summary>
    public const string Rejected = "Rejected";
}