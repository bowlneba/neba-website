using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsReturnFilerGuardTests : IDisposable
{
    private static readonly TaxReturnId Id = TaxReturnId.New();
    private static readonly IReadOnlyList<VendorReturn> One = [new(Id, "record-1")];

    private readonly TaxBanditsServer _server = new();

    public void Dispose() => _server.Dispose();

    [Theory(DisplayName = "TransmitAsync should report Unknown, after one request, for a reply that says nothing sure")]
    [InlineData(500, TestDisplayName = "Server error")]
    [InlineData(408, TestDisplayName = "Request timeout")]
    [InlineData(503, TestDisplayName = "Unavailable")]
    [InlineData(307, TestDisplayName = "Redirect")]
    public async Task TransmitAsync_ShouldNotRetry(int status)
    {
        // Arrange
        _server.Token().Transmit(status);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        _server.RequestsTo("/transmit").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "TransmitAsync should report Unknown for a reply lost after the server acted")]
    public async Task TransmitAsync_ShouldReportUnknown_WhenReplyLost()
    {
        // Arrange
        _server.Token().Transmit(200, "{}");
        using var handler = new LostReplyHandler("/transmit");
        await using var harness = new TaxBanditsHarness(_server, filingHandler: handler);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        _server.RequestsTo("/transmit").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A whole-request 'already transmitted' should be Unknown, not sent")]
    public async Task TransmitAsync_ShouldReportUnknown_WhenWholeRequestAlreadyTransmitted()
    {
        // Arrange
        _server.Token().Transmit(400, """{"Errors":[{"Id":"C00-000138","Message":"Submission Id is already transmitted"}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        reply.Returns.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A per-record 'already transmitted' should report that record sent")]
    public async Task TransmitAsync_ShouldReportAlreadyTransmitted_PerRecord()
    {
        // Arrange
        _server.Token().Transmit(400,
            """{"Form1099Records":{"ErrorRecords":[{"RecordId":"record-1","Errors":[{"Id":"C00-000138"}]}]}}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.For(Id).Outcome.ShouldBe(FilerReturnOutcome.AlreadyTransmitted);
    }

    private static Task<FilerReply<FilerDone>> DeleteAsync(TaxBanditsHarness harness, IReadOnlyList<VendorReturn> returns)
        => harness.Filer.DeleteAsync(
            TaxForm.Misc1099, 2026, "submission-1", returns, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "DeleteAsync with no records should call nothing")]
    public async Task DeleteAsync_ShouldNotCall_WhenEmpty()
    {
        // Arrange
        _server.Token();
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        await DeleteAsync(harness, []);

        // Assert
        _server.RequestsTo("/delete").ShouldBeEmpty();
        _server.RequestsTo("/list").ShouldBeEmpty();
    }

    [Fact(DisplayName = "DeleteAsync should name every record it deletes")]
    public async Task DeleteAsync_ShouldNameRecords()
    {
        // Arrange
        _server.Token().Delete(200, """{"Form1099Records":{"SuccessRecords":[{"RecordId":"record-1","Status":"DELETED"}]}}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await DeleteAsync(harness, One);

        // Assert
        var request = _server.RequestsTo("/delete").ShouldHaveSingleItem();
        request.Query!["recordIds"].ToString().ShouldBe("record-1");
        reply.For(Id).Outcome.ShouldBe(FilerReturnOutcome.Done);
    }

    [Theory(DisplayName = "An answer of 'gone' should count only when the list no longer shows the record")]
    [InlineData("C00-000080", 404, """{"Errors":[{"Id":"C00-000007"}]}""", "Done", TestDisplayName = "Empty list")]
    [InlineData("C00-000108", 200,
        """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","FederalStatus":{"Status":"DELETED"}}],"TotalPages":1}""",
        "Done", TestDisplayName = "Listed as deleted")]
    [InlineData("C00-000080", 200,
        """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","FederalStatus":{"Status":"CREATED"}}],"TotalPages":1}""",
        "Unknown", TestDisplayName = "Still listed as a draft")]
    [InlineData("C00-000108", 200,
        """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","FederalStatus":{"Status":"TRANSMITTED"}}],"TotalPages":1}""",
        "Unknown", TestDisplayName = "Still listed as sent")]
    [InlineData("C00-000080", 500, "", "Unknown", TestDisplayName = "List unreadable")]
    public async Task DeleteAsync_ShouldCheckList(string code, int listStatus, string listBody, string expected)
    {
        // Arrange
        _server.Token()
            .Delete(400, $$"""{"Errors":[{"Id":"{{code}}"}]}""")
            .List(listStatus, listBody);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await DeleteAsync(harness, One);

        // Assert
        reply.For(Id).Outcome.ShouldBe(Enum.Parse<FilerReturnOutcome>(expected));
    }

    [Theory(DisplayName = "ListAsync should not call a partial or unreadable list complete")]
    [InlineData(500, "", TestDisplayName = "Server error")]
    [InlineData(200, "not json", TestDisplayName = "Unreadable")]
    [InlineData(200, """{"Form1099Records":[{"RecordId":"record-1"}],"TotalPages":1}""", TestDisplayName = "Row without ids")]
    public async Task ListAsync_ShouldReportIncomplete(int status, string body)
    {
        // Arrange
        _server.Token().List(status, body);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var list = await harness.Filer.ListAsync(TaxForm.Misc1099, 2026, TestContext.Current.CancellationToken);

        // Assert
        list.Outcome.ShouldNotBe(FilerCallOutcome.Completed);
    }
}
