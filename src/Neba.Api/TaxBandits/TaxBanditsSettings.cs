namespace Neba.Api.TaxBandits;

/// <summary>
/// The TaxBandits keys, which of its two hosts to call, and who files. The keys and environment are required at
/// startup. The payer is checked when staff prepare returns.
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

    /// <summary>TaxBandits' id for the business that files.</summary>
    public string PayerBusinessId { get; init; } = string.Empty;

    public string PayerContactFirstName { get; init; } = string.Empty;

    public string PayerContactLastName { get; init; } = string.Empty;

    public string PayerContactPhone { get; init; } = string.Empty;

    public string PayerContactEmail { get; init; } = string.Empty;

    /// <summary>
    /// The base64 body of TaxBandits' public key, on one line. Blank sends the SSN itself over TLS; filled turns TIN
    /// tokenization on.
    /// </summary>
    public string TinPublicKey { get; init; } = string.Empty;

    public bool HasPayer
        => !string.IsNullOrWhiteSpace(PayerBusinessId)
            && !string.IsNullOrWhiteSpace(PayerContactFirstName)
            && !string.IsNullOrWhiteSpace(PayerContactLastName)
            && !string.IsNullOrWhiteSpace(PayerContactPhone)
            && !string.IsNullOrWhiteSpace(PayerContactEmail);
}