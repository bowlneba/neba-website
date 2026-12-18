using System.Text.Json;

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
        => [.. Requests.Where(request => request.Path.StartsWith(ApiPath, StringComparison.Ordinal)
            || request.Path.StartsWith(FilingApiPath, StringComparison.Ordinal))];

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

    public IReadOnlyList<IRequestMessage> RequestsTo(string pathEnd)
        => [.. Requests.Where(request => request.Path.EndsWith(pathEnd, StringComparison.Ordinal))];

    public TaxBanditsServer Create(int status, string body = "")
        => Reply(Filing("form1099misc/create").UsingPost(), status, body);

    /// <summary>Answers each create with one success row per return sent.</summary>
    public TaxBanditsServer CreateSucceeds(string submissionId = "submission-1", string path = "form1099misc/create")
    {
        _server.Given(Filing(path).UsingPost()).RespondWith(
            Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json")
                .WithBody(request =>
                {
                    using var sent = JsonDocument.Parse(request.Body!);
                    var rows = sent.RootElement.GetProperty("ReturnData").EnumerateArray()
                        .Select(row => row.GetProperty("SequenceId").GetString())
                        .Select(id => new { SequenceId = id, RecordId = $"record-{id}" });

                    return JsonSerializer.Serialize(new
                    {
                        SubmissionId = submissionId,
                        Form1099Records = new { SuccessRecords = rows },
                    });
                }));

        return this;
    }

    public TaxBanditsServer Transmit(int status, string body = "")
        => Reply(Filing("Form1099/transmit").UsingPost(), status, body);

    public TaxBanditsServer Delete(int status, string body = "")
        => Reply(Filing("Form1099/delete").UsingDelete(), status, body);

    public TaxBanditsServer ReturnStatus(int status, string body = "")
        => Reply(Filing("Form1099/status").UsingGet(), status, body);

    public TaxBanditsServer List(int status, string body = "")
        => Reply(Filing("form1099/list").UsingPost(), status, body);

    public TaxBanditsServer Tokenize(int status, string body = "")
        => Reply(Filing("utility/tintokenization").UsingPost(), status, body);

    public TaxBanditsServer Consent(int status, string body = "")
        => Reply(Request.Create().WithPath($"{ApiPath}OnlineAccess/Status").UsingPost(), status, body);

    public TaxBanditsServer Mail(int status, string body = "")
        => Reply(Request.Create().WithPath($"{ApiPath}Utility/RequestPostalByRecordId").UsingPost(), status, body);

    public void Dispose()
    {
        _server.Stop();
        _server.Dispose();
    }

    private static IRequestBuilder SubmitRequest()
        => Request.Create().WithPath($"{ApiPath}TINMatchingRecipients/Request").UsingPost();

    private static IRequestBuilder Filing(string path) => Request.Create().WithPath($"{FilingApiPath}{path}");

    private static IRequestBuilder Get(string path) => Request.Create().WithPath($"{ApiPath}{path}").UsingGet();

    private TaxBanditsServer Reply(IRequestBuilder request, int status, string body)
    {
        _server.Given(request).RespondWith(
            Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));

        return this;
    }
}