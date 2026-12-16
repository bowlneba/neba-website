using Neba.Api.TaxBandits;

using WireMock;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Neba.Api.Tests.TaxBandits;

/// <summary>
/// Stands in for TaxBandits' token and API hosts.
/// </summary>
internal sealed class TaxBanditsServer : IDisposable
{
    private const string TokenPath = "/v2/tbsauth";
    private const string ApiPath = "/v1.7.3/";
    private const string FilingApiPath = "/v2.0.0/";

    private readonly WireMockServer _server = WireMockServer.Start();

    public TaxBanditsHosts Hosts => new(new($"{_server.Url}{TokenPath}"), new($"{_server.Url}{ApiPath}"), new($"{_server.Url}{FilingApiPath}"));

    public string Url => _server.Url!;

    public IReadOnlyList<IRequestMessage> Requests
        => [.. _server.LogEntries.Select(entry => entry.RequestMessage!)];

    public IReadOnlyList<IRequestMessage> ApiRequests
        => [.. Requests.Where(request => request.Path.StartsWith(ApiPath, StringComparison.Ordinal))];

    public TaxBanditsServer Token(int status = 200, string? body = null)
        => Reply(Request.Create().WithPath(TokenPath).UsingGet(), status, body ?? TaxBanditsReplies.Token);

    public TaxBanditsServer Submit(int status, string body = "")
        => Reply(SubmitRequest(), status, body);

    public TaxBanditsServer SubmitFaults()
    {
        _server.Given(SubmitRequest()).RespondWith(Response.Create().WithFault(FaultType.EMPTY_RESPONSE));

        return this;
    }

    public TaxBanditsServer SubmitRedirects(string location)
    {
        _server.Given(SubmitRequest())
            .RespondWith(Response.Create().WithStatusCode(307).WithHeader("Location", location));

        return this;
    }

    public TaxBanditsServer Status(int status, string body = "")
        => Reply(Get("TINMatchingRecipients/Status"), status, body);

    public TaxBanditsServer Businesses(int status, string body)
        => Reply(Get("Business/List"), status, body);

    public TaxBanditsServer Requested(int status, string body)
        => Reply(Get("TINMatchingRecipients/List"), status, body);

    public TaxBanditsServer Requested(string businessId, int page, int status, string body)
        => Reply(
            Get("TINMatchingRecipients/List")
                .WithParam("BusinessId", businessId)
                .WithParam("Page", page.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            status,
            body);

    public void Dispose()
    {
        _server.Stop();
        _server.Dispose();
    }

    private static IRequestBuilder SubmitRequest()
        => Request.Create().WithPath($"{ApiPath}TINMatchingRecipients/Request").UsingPost();

    private static IRequestBuilder Get(string path) => Request.Create().WithPath($"{ApiPath}{path}").UsingGet();

    private TaxBanditsServer Reply(IRequestBuilder request, int status, string body)
    {
        _server.Given(request).RespondWith(
            Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));

        return this;
    }
}