namespace Neba.Api.TaxBandits;

/// <summary>
/// The TaxBandits keys and which of its two hosts to call. Blank until set, so the API does not start without them.
/// </summary>
// A class, not a record: a record would print the secrets from ToString().
internal sealed class TaxBanditsSettings
{
    public const string SectionName = "TaxBandits";

    public string ClientId { get; init; } = string.Empty;

    public string ClientSecret { get; init; } = string.Empty;

    public string UserToken { get; init; } = string.Empty;

    /// <summary>Domain Reference Id of the whitelisted domain, sent as the <c>Referer</c> header.</summary>
    public string ReferenceId { get; init; } = string.Empty;

    /// <summary><c>Sandbox</c> or <c>Live</c>.</summary>
    public string Environment { get; init; } = string.Empty;
}
