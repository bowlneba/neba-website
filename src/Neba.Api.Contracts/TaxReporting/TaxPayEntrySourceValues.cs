namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The names of where a tournament's pay entry count comes from, as the API sends them.
/// The API's TaxPayEntrySource and the website share these.
/// </summary>
public static class TaxPayEntrySourceValues
{
    /// <summary>Counted from the tournament's paid registrations.</summary>
    public const string Registrations = "registrations";
}