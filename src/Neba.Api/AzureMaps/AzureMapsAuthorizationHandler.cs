using System.Net.Http.Headers;

using Azure.Core;

using Microsoft.Extensions.Options;

namespace Neba.Api.AzureMaps;

internal sealed class AzureMapsAuthorizationHandler(
    TokenCredential credential,
    IOptions<AzureMapsGeocodingSettings> settings)
    : DelegatingHandler
{
    internal const string Scope = "https://atlas.microsoft.com/.default";
    internal const string ClientIdHeaderName = "x-ms-client-id";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var token = await credential.GetTokenAsync(new TokenRequestContext([Scope]), cancellationToken);

        request.Headers.Remove(ClientIdHeaderName);
        request.Headers.Add(ClientIdHeaderName, settings.Value.AccountId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        return await base.SendAsync(request, cancellationToken);
    }
}
