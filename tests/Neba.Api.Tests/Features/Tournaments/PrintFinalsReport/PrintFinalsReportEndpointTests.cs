using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintFinalsReport;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.PrintFinalsReport;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintFinalsReportEndpointTests
{
    private static Mock<IQueryHandler<PrintFinalsReportQuery, ErrorOr<FinalsReportFileDto>>> HandlerReturning(
        ErrorOr<FinalsReportFileDto> result,
        CancellationToken ct,
        Action<PrintFinalsReportQuery>? capture = null)
    {
        var mock = new Mock<IQueryHandler<PrintFinalsReportQuery, ErrorOr<FinalsReportFileDto>>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<PrintFinalsReportQuery>(), ct))
            .Callback<PrintFinalsReportQuery, CancellationToken>((query, _) => capture?.Invoke(query))
            .ReturnsAsync(result);
        return mock;
    }

    private static PrintFinalsReportRequest Request(
        string report = "cut-sheet", TournamentId? id = null, int? round = null, bool? includeUndetermined = null)
        => new()
        {
            TournamentId = (id ?? TournamentId.New()).Value.ToString(),
            Report = report,
            Round = round,
            IncludeUndetermined = includeUndetermined
        };

    [Fact(DisplayName = "HandleAsync should send the PDF with its file name")]
    public async Task HandleAsync_ShouldSendThePdf_WhenQuerySucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var file = FinalsReportFileDtoFactory.Create();
        await using var body = new MemoryStream();
        var endpoint = Factory.Create<PrintFinalsReportEndpoint>(
            context => context.Response.Body = body, HandlerReturning(file, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.ContentType.ShouldBe("application/pdf");
        endpoint.HttpContext.Response.Headers.ContentDisposition.ToString().ShouldContain(file.FileName);
        body.ToArray().ShouldBe(file.Content);
    }

    [Theory(DisplayName = "HandleAsync should pass the report and recap choices to the query")]
    [InlineData(null, true)]
    [InlineData(false, false)]
    public async Task HandleAsync_ShouldBuildQuery(bool? asked, bool expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        PrintFinalsReportQuery? captured = null;
        var handler = HandlerReturning(FinalsReportFileDtoFactory.Create(), ct, query => captured = query);
        var endpoint = Factory.Create<PrintFinalsReportEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request("finals-recap-sheet", tournamentId, 32, asked), ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(tournamentId);
        captured.Report.ShouldBe(FinalsReport.FinalsRecapSheet);
        captured.Round.ShouldBe(32);
        captured.IncludeUndetermined.ShouldBe(expected);
    }

    [Fact(DisplayName = "HandleAsync should return 404 for a report there is not")]
    public async Task HandleAsync_ShouldReturn404_WhenReportUnknown()
    {
        // Arrange
        var handler = new Mock<IQueryHandler<PrintFinalsReportQuery, ErrorOr<FinalsReportFileDto>>>(MockBehavior.Strict);
        var endpoint = Factory.Create<PrintFinalsReportEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request("lane-slips"), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    public static TheoryData<ErrorType, int> Failures => new()
    {
        { ErrorType.NotFound, 404 },
        { ErrorType.Conflict, 409 },
        { ErrorType.Unexpected, 500 },
    };

    [Theory(DisplayName = "HandleAsync should answer each kind of error with its status")]
    [MemberData(nameof(Failures))]
    public async Task HandleAsync_ShouldMapErrors(ErrorType type, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var error = Error.Custom((int)type, "Some.Code", "Why.");
        var endpoint = Factory.Create<PrintFinalsReportEndpoint>(HandlerReturning(error, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }
}
