namespace Neba.Api.Tests.TaxBandits;

/// <summary>Sends the request, so the stand-in server acts on it, then drops the reply.</summary>
internal sealed class LostReplyHandler(string pathEnd) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (!request.RequestUri!.AbsolutePath.EndsWith(pathEnd, StringComparison.OrdinalIgnoreCase))
        {
            return response;
        }

        response.Dispose();

        throw new HttpRequestException(HttpRequestError.ResponseEnded, "Reply lost (test).");
    }
}
