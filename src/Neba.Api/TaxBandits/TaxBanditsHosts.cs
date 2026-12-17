namespace Neba.Api.TaxBandits;

/// <summary>
/// TaxBandits' token and API addresses. Fixed in code, so no setting can point the keys anywhere else.
/// <see cref="Api"/> is API 1.7.3 and <see cref="FilingApi"/> is 2.0.0.
/// </summary>
internal sealed record TaxBanditsHosts(Uri Token, Uri Api, Uri FilingApi)
{
    public static readonly TaxBanditsHosts Sandbox = new(
        new("https://testoauth.expressauth.net/v2/tbsauth"),
        new("https://testapi.taxbandits.com/v1.7.3/"),
        new("https://testapi.taxbandits.com/v2.0.0/"));

    public static readonly TaxBanditsHosts Live = new(
        new("https://oauth.expressauth.net/v2/tbsauth"),
        new("https://api.taxbandits.com/v1.7.3/"),
        new("https://api.taxbandits.com/v2.0.0/"));

    public static TaxBanditsHosts? For(string environment)
    {
        return environment?.ToUpperInvariant() switch
        {
            "SANDBOX" => Sandbox,
            "LIVE" => Live,
            _ => null,
        };
    }
}