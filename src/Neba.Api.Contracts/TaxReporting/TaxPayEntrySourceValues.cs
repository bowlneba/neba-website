namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The names of where a tournament's pay entry count comes from, as the API sends them.
/// The API's TaxPayEntrySource and the website share these.
/// </summary>
public static class TaxPayEntrySourceValues
{
    /// <summary>Counted from the tournament's squad scores.</summary>
    public const string SquadScores = "squadScores";

    // TEMPORARY: remove when registrations move to the website.
    /// <summary>A Baker's paid check-ins, copied from the Software.</summary>
    public const string SoftwareCheckIns = "softwareCheckIns";
}
