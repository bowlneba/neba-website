using System.Text.Json.Nodes;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.TaxBandits;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.TaxBandits;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsTinMatcherTests
{
    private static readonly DateOnly From = new(2026, 2, 28);
    private static readonly DateOnly To = new(2026, 3, 2);

    private static async Task<TinSubmitResult> SubmitAsync(
        TaxBanditsHarness harness, CancellationToken ct, Guid? requestId = null, string digits = SsnFactory.ValidSsn)
        => await harness.Matcher.SubmitAsync(
            requestId ?? Guid.NewGuid(), NameFactory.Create(), await harness.SealAsync(digits, ct), ct);

    private static string Refusal(string errorId)
        => $$"""{"Errors":[{"Id":"{{errorId}}","Name":"made-up","Message":"made-up"}]}""";

    [Theory(DisplayName = "SubmitAsync should post the name and hyphenated TIN")]
    [InlineData("900123456", "900-12-3456", "ITIN", TestDisplayName = "Leading nine")]
    [InlineData("123456780", "123-45-6780", "SSN", TestDisplayName = "Social security number")]
    public async Task SubmitAsync_ShouldPostRecipient(string digits, string expectedTin, string expectedType)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().Submit(200, TaxBanditsReplies.Accepted);
        await using var harness = new TaxBanditsHarness(server);
        var requestId = Guid.NewGuid();
        var ssn = await harness.SealAsync(digits, ct);

        // Act
        await harness.Matcher.SubmitAsync(requestId, NameFactory.Create("Testy", "Van Sample"), ssn, ct);

        // Assert
        var request = server.ApiRequests.ShouldHaveSingleItem();
        request.Headers!["Authorization"][0].ShouldBe($"Bearer {TaxBanditsReplies.AccessToken}");
        request.Headers["Referer"][0].ShouldBe(TaxBanditsSettingsFactory.ValidReferenceId);
        var recipient = JsonNode.Parse(request.Body!)!["TINMatchingDetails"]!["Recipients"]!.AsArray().ShouldHaveSingleItem()!;
        recipient["SequenceId"]!.ToString().ShouldBe(requestId.ToString("D"));
        recipient["Name"]!.ToString().ShouldBe("Testy Van Sample");
        recipient["TINType"]!.ToString().ShouldBe(expectedType);
        recipient["TIN"]!.ToString().ShouldBe(expectedTin);
        ((bool)recipient["IsForeign"]!).ShouldBeFalse();
    }

    [Fact(DisplayName = "SubmitAsync should send nothing for a name TaxBandits cannot take")]
    public async Task SubmitAsync_ShouldSendNothing_WhenNameNotSendable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.SubmitAsync(
            Guid.NewGuid(), NameFactory.Create("R2", "Sample"), new Encrypted<BowlerPii>("never read"), ct);

        // Assert
        result.Outcome.ShouldBe(TinSubmitOutcome.NameNotSendable);
        server.Requests.ShouldBeEmpty();
    }

    [Theory(DisplayName = "SubmitAsync should send nothing when it cannot get ready")]
    [InlineData(true, "NotSent", TestDisplayName = "No token")]
    [InlineData(false, "NotPrepared", TestDisplayName = "SSN cannot be decrypted")]
    public async Task SubmitAsync_ShouldSendNothing_WhenNotReady(bool noToken, string outcome)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token(noToken ? 401 : 200);
        await using var harness = new TaxBanditsHarness(server);
        var ssn = noToken ? await harness.SealAsync(SsnFactory.ValidSsn, ct) : new Encrypted<BowlerPii>("not a ciphertext");

        // Act
        var result = await harness.Matcher.SubmitAsync(Guid.NewGuid(), NameFactory.Create(), ssn, ct);

        // Assert
        result.Outcome.ToString().ShouldBe(outcome);
        server.ApiRequests.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SubmitAsync should drop the token after a 401")]
    public async Task SubmitAsync_ShouldDropToken_WhenUnauthorized()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().Submit(401);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var first = await SubmitAsync(harness, ct);
        await SubmitAsync(harness, ct);

        // Assert
        first.Outcome.ShouldBe(TinSubmitOutcome.NotSent);
        server.Requests.Count(request => request.Method == "GET").ShouldBe(2);
    }

    [Theory(DisplayName = "SubmitAsync should read the HTTP status")]
    [InlineData(402, "NoCredit", TestDisplayName = "402")]
    [InlineData(429, "RateLimited", TestDisplayName = "429")]
    [InlineData(408, "Unknown", TestDisplayName = "408")]
    [InlineData(500, "Unknown", TestDisplayName = "500")]
    [InlineData(502, "Unknown", TestDisplayName = "502")]
    [InlineData(503, "Unknown", TestDisplayName = "503")]
    public async Task SubmitAsync_ShouldPostOnceAndMapStatus(int status, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().Submit(status);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await SubmitAsync(harness, ct);

        // Assert
        result.Outcome.ShouldBe(Enum.Parse<TinSubmitOutcome>(expected));
        server.ApiRequests.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "SubmitAsync should read a refusal's error id")]
    [InlineData("AUTH-100018", "NotSent", TestDisplayName = "Expired token")]
    [InlineData("CreditsNotSufficient", "NoCredit", TestDisplayName = "No credit")]
    [InlineData("F00-100258", "Rejected", TestDisplayName = "Invalid TIN")]
    public async Task SubmitAsync_ShouldMapErrorId(string errorId, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().Submit(400, Refusal(errorId));
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await SubmitAsync(harness, ct);

        // Assert
        result.Outcome.ShouldBe(Enum.Parse<TinSubmitOutcome>(expected));
    }

    [Fact(DisplayName = "SubmitAsync should report a locked SSN")]
    public async Task SubmitAsync_ShouldReturnNoTriesLeft_WhenTinLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var reply = TaxBanditsReplies.LockedTin;
        using var server = new TaxBanditsServer().Token().Submit(400, reply);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await SubmitAsync(harness, ct, TaxBanditsReplies.RequestIdOf(reply));

        // Assert
        result.Outcome.ShouldBe(TinSubmitOutcome.NoTriesLeft);
    }

    [Theory(DisplayName = "SubmitAsync should return the ids, answer and tries of an accepted request")]
    [InlineData(false, "Pending", TestDisplayName = "New request")]
    [InlineData(true, "NotMatched", TestDisplayName = "Repeat of a failed pair")]
    public async Task SubmitAsync_ShouldReturnAccepted(bool repeat, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var reply = repeat ? TaxBanditsReplies.AcceptedAlreadyFailed : TaxBanditsReplies.Accepted;
        using var server = new TaxBanditsServer().Token().Submit(200, reply);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await SubmitAsync(harness, ct, TaxBanditsReplies.RequestIdOf(reply));

        // Assert
        result.Outcome.ShouldBe(TinSubmitOutcome.Accepted);
        result.SubmissionId.ShouldBe(TaxBanditsReplies.Field(reply, "SubmissionId"));
        result.RecordId.ShouldBe(TaxBanditsReplies.Field(reply, "TINMatchingRecords", "SuccessRecords", "0", "RecordId"));
        result.Answer.ShouldBe(Enum.Parse<TinAnswer>(expected));
        result.TriesLeft.ShouldBe(2);
    }

    [Theory(DisplayName = "SubmitAsync should report Unknown when an OK reply does not hold the request")]
    [InlineData("{}", TestDisplayName = "Empty")]
    [InlineData("not json", TestDisplayName = "Unreadable")]
    [InlineData("""{"SubmissionId":"s","TINMatchingRecords":{"SuccessRecords":[{"SequenceId":"another","RecordId":"r"}]}}""",
        TestDisplayName = "Another request")]
    public async Task SubmitAsync_ShouldReturnUnknown_WhenReplyDoesNotHoldTheRequest(string body)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().Submit(200, body);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await SubmitAsync(harness, ct);

        // Assert
        result.Outcome.ShouldBe(TinSubmitOutcome.Unknown);
    }

    [Fact(DisplayName = "SubmitAsync should report NotSent when the API cannot be reached")]
    public async Task SubmitAsync_ShouldReturnNotSent_WhenConnectionFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        var hosts = new TaxBanditsHosts(server.Hosts.Token, new("http://unreachable.invalid/v1.7.3/"), server.Hosts.FilingApi);
        await using var harness = new TaxBanditsHarness(server, hosts: hosts);

        // Act
        var result = await SubmitAsync(harness, ct);

        // Assert
        result.Outcome.ShouldBe(TinSubmitOutcome.NotSent);
    }

    [Fact(DisplayName = "SubmitAsync should report Unknown when the connection drops after the send")]
    public async Task SubmitAsync_ShouldReturnUnknown_WhenConnectionDrops()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().SubmitFaults();
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await SubmitAsync(harness, ct);

        // Assert
        result.Outcome.ShouldBe(TinSubmitOutcome.Unknown);
    }

    [Fact(DisplayName = "SubmitAsync should not follow a redirect")]
    public async Task SubmitAsync_ShouldNotFollowRedirect()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var elsewhere = new TaxBanditsServer();
        using var server = new TaxBanditsServer().Token().SubmitRedirects($"{elsewhere.Url}/v1.7.3/TINMatchingRecipients/Request");
        await using var harness = new TaxBanditsHarness(server);

        // Act
        await SubmitAsync(harness, ct);

        // Assert
        elsewhere.Requests.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The TaxBandits clients should time out after ten and thirty seconds")]
    public async Task Clients_ShouldHaveShortTimeouts()
    {
        // Arrange
        using var server = new TaxBanditsServer();
        await using var harness = new TaxBanditsHarness(server);

        // Act
        using var token = harness.Clients.CreateClient(TaxBanditsConfiguration.TokenClient);
        using var api = harness.Clients.CreateClient(TaxBanditsConfiguration.ApiClient);

        // Assert
        token.Timeout.ShouldBe(TimeSpan.FromSeconds(10));
        api.Timeout.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Theory(DisplayName = "SubmitAsync should log no SSN, name, token or credential")]
    [InlineData("refused", TestDisplayName = "Vendor error echoing the data")]
    [InlineData("faults", TestDisplayName = "Connection dropped")]
    [InlineData("throws", TestDisplayName = "Transport error echoing the data")]
    [InlineData("garbage", TestDisplayName = "Unreadable reply")]
    public async Task SubmitAsync_ShouldLogNothingSensitive(string reply)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        const string echo = "TIN 900-12-3456 900123456 for Zebulon Quackenbush";
        using var server = new TaxBanditsServer().Token();
        _ = reply switch
        {
            "refused" => server.Submit(400, $$"""{"Errors":[{"Id":"F00-000001","Message":"{{echo}}"}]}"""),
            "faults" => server.SubmitFaults(),
            "garbage" => server.Submit(200, echo),
            _ => server, // the handler below throws before anything is sent
        };
        using var throws = new ThrowingHandler(echo);
        await using var harness = new TaxBanditsHarness(server, reply == "throws" ? throws : null);
        var ssn = await harness.SealAsync(SsnFactory.ValidSsn, ct);

        // Act
        await harness.Matcher.SubmitAsync(Guid.NewGuid(), NameFactory.Create("Zebulon", "Quackenbush"), ssn, ct);

        // Assert
        if (reply != "throws")
        {
            server.ApiRequests[0].Body.ShouldNotBeNull().ShouldContain("900-12-3456"); // the data was in play
        }

        var records = harness.Logs.GetSnapshot();
        records.ShouldNotBeEmpty();
        SsnLeakAssertions.ShouldHoldNone(records,
        [
            .. SsnLeakAssertions.SecretsFor(SsnFactory.ValidSsn, ssn.Value),
            "Zebulon", "Quackenbush",
            server.Requests[0].Headers!["Authentication"][0], TaxBanditsReplies.AccessToken,
            TaxBanditsSettingsFactory.ValidClientSecret, TaxBanditsSettingsFactory.ValidUserToken,
            TaxBanditsSettingsFactory.ValidReferenceId,
        ]);
    }

    [Theory(DisplayName = "GetStatusAsync should read the recorded status replies")]
    [InlineData(false, "NotMatched", TestDisplayName = "Failed")]
    [InlineData(true, "Matched", TestDisplayName = "Success")]
    public async Task GetStatusAsync_ShouldReturnAnswer(bool matched, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var reply = matched ? TaxBanditsReplies.StatusMatched : TaxBanditsReplies.StatusFailed;
        using var server = new TaxBanditsServer().Token().Status(200, reply);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.GetStatusAsync(
            "sub mission&1", TaxBanditsReplies.Field(reply, "RecordId"), ct);

        // Assert
        result.Outcome.ShouldBe(TinLookupOutcome.Found);
        result.Answer.ShouldBe(Enum.Parse<TinAnswer>(expected));
        server.ApiRequests.ShouldHaveSingleItem().Query!["SubmissionId"].ToString().ShouldBe("sub mission&1");
    }

    [Theory(DisplayName = "GetStatusAsync should say when there is no answer to read")]
    [InlineData(404, "NotFound", TestDisplayName = "No record")]
    [InlineData(401, "Unavailable", TestDisplayName = "Unauthorized")]
    [InlineData(500, "Unavailable", TestDisplayName = "Server error")]
    [InlineData(200, "Unavailable", TestDisplayName = "Another record")]
    public async Task GetStatusAsync_ShouldReturnOutcome(int status, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var body = status == 404 ? TaxBanditsReplies.StatusUnknown : TaxBanditsReplies.StatusMatched;
        using var server = new TaxBanditsServer().Token().Status(status, body);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.GetStatusAsync("submission", "another-record", ct);

        // Assert
        result.Outcome.ShouldBe(Enum.Parse<TinLookupOutcome>(expected));
    }

    [Fact(DisplayName = "FindAsync should find a request in the recorded list")]
    public async Task FindAsync_ShouldReturnFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var list = TaxBanditsReplies.Requests;
        using var server = new TaxBanditsServer().Token()
            .Businesses(200, TaxBanditsReplies.Businesses)
            .Requested(200, list);
        await using var harness = new TaxBanditsHarness(server);
        var requestId = Guid.Parse(TaxBanditsReplies.Field(list, "TINMatchingRecords", "0", "SequenceId"));

        // Act
        var result = await harness.Matcher.FindAsync(requestId, From, To, ct);

        // Assert
        result.Outcome.ShouldBe(TinLookupOutcome.Found);
        result.SubmissionId.ShouldBe(TaxBanditsReplies.Field(list, "TINMatchingRecords", "0", "SubmissionId"));
        result.RecordId.ShouldBe(TaxBanditsReplies.Field(list, "TINMatchingRecords", "0", "RecordId"));
        var query = server.ApiRequests[1].Query!;
        query["BusinessId"].ToString().ShouldBe(TaxBanditsReplies.Field(TaxBanditsReplies.Businesses, "Businesses", "0", "BusinessId"));
        query["FromDate"].ToString().ShouldBe("02/28/2026");
        query["ToDate"].ToString().ShouldBe("03/02/2026");
        query["PageSize"].ToString().ShouldBe("100");
    }

    [Fact(DisplayName = "FindAsync should report NotFound when no business holds the request")]
    public async Task FindAsync_ShouldReturnNotFound_WhenNoRequests()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token()
            .Businesses(200, """{"Businesses":[{"BusinessId":"a"},{"BusinessId":"b"}],"TotalPages":1}""")
            .Requested(404, TaxBanditsReplies.NoRequests);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.FindAsync(Guid.NewGuid(), From, To, ct);

        // Assert
        result.Outcome.ShouldBe(TinLookupOutcome.NotFound);
        server.ApiRequests.Skip(1).Select(request => request.Query!["BusinessId"].ToString()).ShouldBe(["a", "b"]);
    }

    [Theory(DisplayName = "FindAsync should report Unavailable when it cannot search every business")]
    [InlineData(404, "{}", TestDisplayName = "Business list not found")]
    [InlineData(500, "{}", TestDisplayName = "Business list fails")]
    [InlineData(200, """{"Businesses":[],"TotalPages":1}""", TestDisplayName = "No business")]
    [InlineData(200, """{"Businesses":[{"BusinessId":"a"}],"TotalPages":2}""", TestDisplayName = "More than one page")]
    public async Task FindAsync_ShouldReturnUnavailable_WhenBusinessesUnknown(int status, string body)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token().Businesses(status, body);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.FindAsync(Guid.NewGuid(), From, To, ct);

        // Assert
        result.Outcome.ShouldBe(TinLookupOutcome.Unavailable);
    }

    [Fact(DisplayName = "FindAsync should read the next page after a full one")]
    public async Task FindAsync_ShouldPage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var requestId = Guid.NewGuid();
        using var server = new TaxBanditsServer().Token()
            .Businesses(200, """{"Businesses":[{"BusinessId":"a"}],"TotalPages":1}""")
            .Requested("a", 1, 200, Page(100))
            .Requested("a", 2, 200,
                $$"""{"TINMatchingRecords":[{"SubmissionId":"s","RecordId":"r","SequenceId":"{{requestId}}","Status":"SUCCESS"}]}""");
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.FindAsync(requestId, From, To, ct);

        // Assert
        result.ShouldBe(new TinLookupResult(TinLookupOutcome.Found, "s", "r", TinAnswer.Matched));
    }

    [Theory(DisplayName = "FindAsync should report Unavailable rather than NotFound when the search is incomplete")]
    [InlineData("full", TestDisplayName = "Ten full pages")]
    [InlineData("fails", TestDisplayName = "A list request fails")]
    [InlineData("no ids", TestDisplayName = "A match without its ids")]
    public async Task FindAsync_ShouldReturnUnavailable_WhenSearchIncomplete(string reply)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var requestId = Guid.NewGuid();
        using var server = new TaxBanditsServer().Token()
            .Businesses(200, """{"Businesses":[{"BusinessId":"a"}],"TotalPages":1}""");
        _ = reply switch
        {
            "full" => server.Requested(200, Page(100)),
            "fails" => server.Requested(500, "{}"),
            _ => server.Requested(200, $$"""{"TINMatchingRecords":[{"SequenceId":"{{requestId}}"}]}"""),
        };
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var result = await harness.Matcher.FindAsync(requestId, From, To, ct);

        // Assert
        result.Outcome.ShouldBe(TinLookupOutcome.Unavailable);
    }

    private static string Page(int count)
        => new JsonObject
        {
            ["TINMatchingRecords"] = new JsonArray(
                [.. Enumerable.Range(0, count).Select(i => new JsonObject { ["SequenceId"] = $"other-{i}" })]),
        }.ToJsonString();

    private sealed class ThrowingHandler(string message) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new InvalidOperationException(message);
    }
}