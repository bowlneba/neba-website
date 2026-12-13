namespace Neba.Api.TaxBandits;

/// <summary>
/// TaxBandits' token and API addresses. Fixed in code, so no setting can point the keys anywhere else.
/// </summary>
internal sealed record TaxBanditsHosts(Uri Token, Uri Api)
{
    public static readonly TaxBanditsHosts Sandbox = new(
        new("https://testoauth.expressauth.net/v2/tbsauth"),
        new("https://testapi.taxbandits.com/v1.7.3/"));

    public static readonly TaxBanditsHosts Live = new(
        new("https://oauth.expressauth.net/v2/tbsauth"),
        new("https://api.taxbandits.com/v1.7.3/"));

    public static TaxBanditsHosts? For(string environment)
    {
        if (string.Equals(environment, "Sandbox", StringComparison.OrdinalIgnoreCase))
        {
            return Sandbox;
        }

        return string.Equals(environment, "Live", StringComparison.OrdinalIgnoreCase) ? Live : null;
    }
}
