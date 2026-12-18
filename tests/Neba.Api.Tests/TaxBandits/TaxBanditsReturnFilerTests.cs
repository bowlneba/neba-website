using System.Text.Json.Nodes;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.TaxBandits;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.TaxBandits;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsReturnFilerTests : IDisposable
{
    private const string Ssn = "523456789";

    private static readonly TaxReturnId First = TaxReturnId.New();
    private static readonly TaxReturnId Second = TaxReturnId.New();
    private static readonly IReadOnlyList<VendorReturn> One = [new(First, "record-1")];
    private static readonly IReadOnlyList<VendorReturn> Two = [new(First, "record-1"), new(Second, "record-2")];

    private readonly TaxBanditsServer _server = new();

    public void Dispose() => _server.Dispose();

    private static async Task<NewReturn> NewReturnAsync(
        TaxBanditsHarness harness, TaxReturnId id, CancellationToken ct, string? draftHash = null,
        Encrypted<BowlerPii>? sealedSsn = null)
    {
        var hash = TestBowlerPii.Hash(Ssn);

        return new NewReturn
        {
            Id = id,
            BowlerId = BowlerId.New(),
            Draft = TaxReturnDraftInputFactory.Create(ssnHash: draftHash ?? hash.Value),
            Delivery = DeliveryMethod.PostalOnly,
            Ssn = new TinSsn(sealedSsn ?? await harness.SealAsync(Ssn, ct), hash),
        };
    }

    private static CreateReturnsRequest Request(params NewReturn[] returns) => new(TaxForm.Misc1099, 2026, returns);

    [Fact(DisplayName = "Create should send the payer, recipient, amount, delivery and PayeeRef")]
    public async Task CreateAsync_ShouldBuildRequest()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().CreateSucceeds();
        await using var harness = new TaxBanditsHarness(_server);
        var item = await NewReturnAsync(harness, First, ct);

        // Act
        var reply = await harness.Filer.CreateAsync(Request(item), ct);

        // Assert
        reply.For(First).Value.ShouldBe(new CreatedReturn("submission-1", $"record-{First}"));
        var body = JsonNode.Parse(_server.RequestsTo("/create").ShouldHaveSingleItem().Body!)!;
        var payer = body["ReturnHeader"]!["Business"]!;
        payer["BusinessId"]!.GetValue<string>().ShouldBe(TaxBanditsSettingsFactory.ValidPayerBusinessId);
        payer["ContactDetails"]!["Email"]!.GetValue<string>().ShouldBe(TaxBanditsSettingsFactory.ValidPayerContactEmail);
        body["SubmissionManifest"]!["TaxYear"]!.GetValue<string>().ShouldBe("2026");
        var sent = body["ReturnData"]![0]!;
        sent["ReturnManifest"]!["IsForced"]!.GetValue<bool>().ShouldBeFalse();
        sent["ReturnManifest"]!["DistributionDetails"]!["DistributionType"]!.GetValue<string>().ShouldBe("POSTAL_ONLY");
        sent["Recipient"]!["PayeeRef"]!.GetValue<string>().ShouldBe(item.BowlerId.ToString());
        sent["Recipient"]!["TINDetails"]!["TIN"]!.GetValue<string>().ShouldBe("523-45-6789");
        sent["Recipient"]!["IndividualNm"]!["FirstNm"]!.GetValue<string>().ShouldBe(item.Draft.Name.FirstName);
        sent["MISCFormData"]!["OtherIncome"]!.GetValue<decimal>().ShouldBe(item.Draft.Amounts.Total);
    }

    [Fact(DisplayName = "An NEC create should use the NEC path and send the pay in box 1, with no MISC body")]
    public async Task CreateAsync_ShouldBuildNecRequest()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().CreateSucceeds(path: "form1099nec/create");
        await using var harness = new TaxBanditsHarness(_server);
        var item = await NewReturnAsync(harness, First, ct);
        item = item with
        {
            Draft = TaxReturnDraftInputFactory.Create(
                amounts: ReturnAmountsFactory.Create(0m, 0m, pay: 750m), ssnHash: item.Ssn.Hash.Value),
        };

        // Act
        var reply = await harness.Filer.CreateAsync(new CreateReturnsRequest(TaxForm.Nec1099, 2026, [item]), ct);

        // Assert
        reply.For(First).Value.ShouldBe(new CreatedReturn("submission-1", $"record-{First}"));
        var sent = JsonNode.Parse(_server.RequestsTo("/form1099nec/create").ShouldHaveSingleItem().Body!)!["ReturnData"]![0]!;
        sent["NECFormData"]!["NEC"]!.GetValue<decimal>().ShouldBe(750m);
        sent.AsObject().ContainsKey("MISCFormData").ShouldBeFalse();
    }

    [Theory(DisplayName = "ListAsync should ask for the form type of the form listed")]
    [InlineData("1099-misc", "FORM1099MISC", TestDisplayName = "1099-MISC")]
    [InlineData("1099-nec", "FORM1099NEC", TestDisplayName = "1099-NEC")]
    public async Task ListAsync_ShouldSendFormType(string form, string formType)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().List(404, """{"Errors":[{"Id":"C00-000007","Name":"Records","Message":"No records found"}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        await harness.Filer.ListAsync(TaxForm.FromName(form), 2026, ct);

        // Assert
        var body = JsonNode.Parse(_server.RequestsTo("/list").ShouldHaveSingleItem().Body!)!;
        body["FormTypes"]![0]!.GetValue<string>().ShouldBe(formType);
    }

    [Fact(DisplayName = "A changed SSN should be refused and not sent")]
    public async Task CreateAsync_ShouldRefuseChangedSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().CreateSucceeds();
        await using var harness = new TaxBanditsHarness(_server);
        var item = await NewReturnAsync(harness, First, ct, draftHash: TestBowlerPii.Hash("523456780").Value);

        // Act
        var reply = await harness.Filer.CreateAsync(Request(item), ct);

        // Assert
        reply.For(First).Outcome.ShouldBe(FilerReturnOutcome.Refused);
        _server.RequestsTo("/create").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Failed records should be refused one by one")]
    public async Task CreateAsync_ShouldReportPartial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().Create(200,
            $$$"""{"SubmissionId":"submission-1","Form1099Records":{"SuccessRecords":[{"SequenceId":"{{{First}}}","RecordId":"record-1"}],"ErrorRecords":[{"SequenceId":"{{{Second}}}","Errors":[{"Id":"F00-000001","Name":"City"}]}]}}""");
        await using var harness = new TaxBanditsHarness(_server);
        var first = await NewReturnAsync(harness, First, ct);
        var second = await NewReturnAsync(harness, Second, ct);

        // Act
        var reply = await harness.Filer.CreateAsync(Request(first, second), ct);

        // Assert
        reply.For(First).Outcome.ShouldBe(FilerReturnOutcome.Done);
        reply.For(Second).Outcome.ShouldBe(FilerReturnOutcome.Refused);
        reply.For(Second).Error.ShouldBe(new FilerError("F00-000001", "City"));
    }

    [Theory(DisplayName = "No payer, no token or no decrypt should send nothing")]
    [InlineData("payer", TestDisplayName = "No payer")]
    [InlineData("token", TestDisplayName = "No token")]
    [InlineData("decrypt", TestDisplayName = "No decrypt")]
    public async Task CreateAsync_ShouldNotSend(string missing)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token(missing == "token" ? 500 : 200).CreateSucceeds();
        var settings = TaxBanditsSettingsFactory.Create(payerBusinessId: missing == "payer" ? "" : null);
        await using var harness = new TaxBanditsHarness(_server, settings: settings);
        var item = await NewReturnAsync(harness, First, ct,
            sealedSsn: missing == "decrypt" ? new Encrypted<BowlerPii>("not a ciphertext") : null);

        // Act
        var reply = await harness.Filer.CreateAsync(Request(item), ct);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.NotSent);
        _server.RequestsTo("/create").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Status codes and vendor codes should map to our outcomes")]
    [InlineData(401, "", "NotSent", TestDisplayName = "Unauthorized")]
    [InlineData(402, "", "NoCredit", TestDisplayName = "Payment required")]
    [InlineData(429, "", "RateLimited", TestDisplayName = "Too many requests")]
    [InlineData(400, """{"Errors":[{"Id":"AUTH-100018"}]}""", "NotSent", TestDisplayName = "Expired token")]
    [InlineData(400, """{"Errors":[{"Id":"CreditsNotSufficient"}]}""", "NoCredit", TestDisplayName = "No credit")]
    [InlineData(400, """{"Errors":[{"Id":"F00-000001"}]}""", "Refused", TestDisplayName = "Refused")]
    public async Task ExchangeAsync_ShouldMapOutcomes(int status, string body, string expected)
    {
        // Arrange
        _server.Token().Transmit(status, body);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ToString().ShouldBe(expected);
    }

    [Fact(DisplayName = "Each record of a send should get its own result")]
    public async Task TransmitAsync_ShouldReadPartial()
    {
        // Arrange
        _server.Token().Transmit(200,
            """{"Form1099Records":{"SuccessRecords":[{"RecordId":"record-1"}],"ErrorRecords":[{"RecordId":"record-2","Errors":[{"Id":"F00-000001"}]}]}}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", Two, TestContext.Current.CancellationToken);

        // Assert
        reply.For(First).Outcome.ShouldBe(FilerReturnOutcome.Done);
        reply.For(Second).Outcome.ShouldBe(FilerReturnOutcome.Refused);
    }

    [Fact(DisplayName = "Status should read filing, online access, mailing and rejection")]
    public async Task GetStatusAsync_ShouldReadEveryPart()
    {
        // Arrange
        _server.Token().ReturnStatus(200,
            """{"Form1099Records":[{"RecordId":"record-1","FederalStatus":{"Status":"REJECTED","Errors":[{"Id":"R0000-904-01","Name":"TIN"}]},"Distribution":{"PostalStatus":{"Status":"MAILED"},"OnlineAccessStatus":{"Status":"EMAIL_SENT"}}}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.GetStatusAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.For(First).Value.ShouldBe(new VendorReturnStatus(
            VendorFilingStatus.Rejected, OnlineAccessStatus.EmailSent, MailingStatus.Initiated,
            new FilerError("R0000-904-01", "TIN")));
    }

    [Fact(DisplayName = "A deleted record in a group should be found by asking one at a time")]
    public async Task GetStatusAsync_ShouldAskOneByOne()
    {
        // Arrange
        _server.Token().ReturnStatus(400, """{"Errors":[{"Id":"C00-000108"}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.GetStatusAsync("submission-1", Two, TestContext.Current.CancellationToken);

        // Assert
        _server.RequestsTo("/status").Count.ShouldBe(3);
        reply.For(First).Value!.Filing.ShouldBe(VendorFilingStatus.Deleted);
        reply.For(Second).Value!.Filing.ShouldBe(VendorFilingStatus.Deleted);
    }

    [Fact(DisplayName = "List should read every page")]
    public async Task ListAsync_ShouldReadPages()
    {
        // Arrange
        _server.Token().List(200,
            """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","PayeeRef":"bowler","FederalStatus":{"Status":"CREATED"}}],"TotalPages":2}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var list = await harness.Filer.ListAsync(TaxForm.Misc1099, 2026, TestContext.Current.CancellationToken);

        // Assert
        list.Outcome.ShouldBe(FilerCallOutcome.Completed);
        _server.RequestsTo("/list").Count.ShouldBe(2);
        list.Returns.Count.ShouldBe(2);
        list.Returns[0].ShouldBe(new FoundReturn("submission-1", "record-1", "bowler", VendorFilingStatus.Draft));
    }

    [Fact(DisplayName = "A 404 'no records found' should be an empty, complete list")]
    public async Task ListAsync_ShouldReadAnEmptyList()
    {
        // Arrange
        _server.Token().List(404, """{"Errors":[{"Id":"C00-000007"}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var list = await harness.Filer.ListAsync(TaxForm.Misc1099, 2026, TestContext.Current.CancellationToken);

        // Assert
        list.Outcome.ShouldBe(FilerCallOutcome.Completed);
        list.Returns.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Consent should read consent and online access")]
    public async Task GetConsentAsync_ShouldRead()
    {
        // Arrange
        _server.Token().Consent(200,
            """{"Form1099Records":{"SuccessRecords":[{"RecordId":"record-1","ConsentStatus":"Consented","OnlineAccessStatus":"PDF_VIEWED"}]}}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.GetConsentAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.For(First).Value.ShouldBe(new VendorConsent(ConsentStatus.Consented, OnlineAccessStatus.EmailSent));
    }

    [Fact(DisplayName = "A mail order should report each record")]
    public async Task OrderMailAsync_ShouldRead()
    {
        // Arrange
        _server.Token().Mail(200, """{"SuccessRecords":[{"RecordId":"record-1"}],"ErrorRecords":[{"RecordId":"record-2","Errors":[{"Id":"F00-000001"}]}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.OrderMailAsync(Two, TestContext.Current.CancellationToken);

        // Assert
        reply.For(First).Outcome.ShouldBe(FilerReturnOutcome.Done);
        reply.For(Second).Outcome.ShouldBe(FilerReturnOutcome.Refused);
    }

    [Fact(DisplayName = "A mail order right after a send should be not yet allowed")]
    public async Task OrderMailAsync_ShouldReportNotYet()
    {
        // Arrange
        _server.Token().Mail(400, """{"Errors":[{"Message":"Form has not been transmitted"}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.OrderMailAsync(One, TestContext.Current.CancellationToken);

        // Assert
        reply.For(First).Outcome.ShouldBe(FilerReturnOutcome.NotYetAllowed);
    }

    [Theory(DisplayName = "A 200 list without a readable record list should be unknown, never empty")]
    [InlineData("{}", TestDisplayName = "No record list")]
    [InlineData("""{"Form1099Records":{"Other":[]}}""", TestDisplayName = "Another kind of set")]
    [InlineData("""{"Form1099Records":[{"RecordId":5}],"TotalPages":1}""", TestDisplayName = "Unreadable records")]
    public async Task ListAsync_ShouldBeUnknown_WhenTheReplyHoldsNoList(string body)
    {
        // Arrange
        _server.Token().List(200, body);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var list = await harness.Filer.ListAsync(TaxForm.Misc1099, 2026, TestContext.Current.CancellationToken);

        // Assert
        list.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        list.Returns.ShouldBeEmpty();
    }
}