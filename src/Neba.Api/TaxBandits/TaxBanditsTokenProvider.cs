using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ErrorOr;

using Microsoft.Extensions.Options;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Gets TaxBandits' access token and holds it in memory until shortly before it expires.
/// </summary>
internal sealed class TaxBanditsTokenProvider(
    IHttpClientFactory clients,
    IOptions<TaxBanditsSettings> options,
    TaxBanditsHosts hosts,
    TimeProvider clock,
    ILogger<TaxBanditsTokenProvider> logger)
    : IDisposable
{
    private static readonly TimeSpan RenewEarly = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _gate = new(1, 1);

    private Cached? _cached;

    public async Task<ErrorOr<string>> GetAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);

        try
        {
            return _cached is { } cached && clock.GetUtcNow() < cached.ExpiresAt - RenewEarly
                ? cached.Value
                : await RequestAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ErrorOr<string>> RequestNewAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);

        try
        {
            return await RequestAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Drop() => _cached = null;

    public void Dispose() => _gate.Dispose();

    [SuppressMessage("Design", "CA1031", Justification = "Any failure becomes our own code; vendor text must not travel.")]
    private async Task<ErrorOr<string>> RequestAsync(CancellationToken ct)
    {
        var settings = options.Value;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, hosts.Token);
            request.Headers.TryAddWithoutValidation("Authentication", Sign(settings));
            request.Headers.TryAddWithoutValidation("Referer", settings.ReferenceId);

            using var response = await clients.CreateClient(TaxBanditsConfiguration.TokenClient).SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogTaxBanditsTokenRefused((int)response.StatusCode);

                return Error.Failure("TaxBandits.Token.Refused", "The token request was refused.");
            }

            var body = await response.Content.ReadFromJsonAsync<TokenResponse>(TaxBanditsJson.Options, ct);

            if (string.IsNullOrEmpty(body?.AccessToken))
            {
                return Error.Failure("TaxBandits.Token.Unreadable", "The token reply held no token.");
            }

            _cached = new Cached(body.AccessToken, clock.GetUtcNow().AddSeconds(body.ExpiresIn));

            return body.AccessToken;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // The type name only: a message could carry vendor text.
            logger.LogTaxBanditsCallFailed("Token", exception.GetType().Name);

            return Error.Failure("TaxBandits.Token.Unreachable", "The token request failed.");
        }
    }

    // Signed by hand, so no library key-size rule can reject the client secret.
    private string Sign(TaxBanditsSettings settings)
    {
        var header = Base64Url.EncodeToString("""{"alg":"HS256","typ":"JWT"}"""u8);
        var claims = Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(new
        {
            iss = settings.ClientId,
            sub = settings.ClientId,
            aud = settings.UserToken,
            iat = clock.GetUtcNow().ToUnixTimeSeconds(),
        }));
        var signingInput = $"{header}.{claims}";
        var signature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(settings.ClientSecret), Encoding.ASCII.GetBytes(signingInput));

        return $"{signingInput}.{Base64Url.EncodeToString(signature)}";
    }

    // A class, not a record: a record would print the token from ToString().
    private sealed class Cached(string value, DateTimeOffset expiresAt)
    {
        public string Value { get; } = value;

        public DateTimeOffset ExpiresAt { get; } = expiresAt;
    }
}
