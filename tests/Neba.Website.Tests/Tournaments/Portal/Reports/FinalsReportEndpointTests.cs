using System.Net;
using System.Net.Http.Headers;
using System.Text;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Reports;
using Neba.Website.Tests.TestSupport;

using Refit.Testing;

using ContentDisposition = System.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Tests.Tournaments.Portal.Reports;

[UnitTest]
[Component("Website.Tournaments.Portal.Reports")]
public sealed class FinalsReportEndpointTests : IDisposable
{
    private const string TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4");

    private readonly FakeLogger<TournamentAreaCatalog> _logger = new();
    private readonly ApiResponses _responses = new();

    public void Dispose() => _responses.Dispose();

    private static ByteArrayContent PdfContent(string? fileName)
    {
        var content = new ByteArrayContent(Pdf);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        if (fileName is not null)
        {
            content.Headers.ContentDisposition = new ContentDisposition("attachment") { FileName = fileName };
        }

        return content;
    }

    private static Mock<ITournamentReportsApi> Api(Refit.IApiResponse<HttpContent> response)
    {
        var api = new Mock<ITournamentReportsApi>(MockBehavior.Strict);
        api.Setup(a => a.PrintFinalsReportAsync(TournamentId, "cut-sheet", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        return api;
    }

    private async Task<(HttpContext Context, string Body)> ExecuteAsync(ITournamentReportsApi api)
    {
        await using var body = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Response.Body = body;

        var result = await FinalsReportEndpoint.GetAsync(
            new(TournamentId, "cut-sheet", null, null), api, context, _logger,
            TestContext.Current.CancellationToken);
        await result.ExecuteAsync(context);

        return (context, Encoding.ASCII.GetString(body.ToArray()));
    }

    [Theory(DisplayName = "The PDF should open in the tab, under the API's file name")]
    [InlineData("cut-sheet-2027-07-11.pdf", "cut-sheet-2027-07-11.pdf", TestDisplayName = "Named")]
    [InlineData(null, "report.pdf", TestDisplayName = "Unnamed")]
    public async Task GetAsync_ShouldReturnThePdfInline(string? fileName, string expected)
    {
        // Arrange
        using var content = PdfContent(fileName);
        using var response = new StubApiResponse<HttpContent>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = content
        };

        // Act
        var (context, body) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        context.Response.ContentType.ShouldBe("application/pdf");
        context.Response.Headers.ContentDisposition.ToString().ShouldStartWith($"inline; filename={expected}");
        context.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        body.ShouldBe("%PDF-1.4");
    }

    [Theory(DisplayName = "Each failure should answer with words, so the portal does not swap in its no-access page")]
    [InlineData(HttpStatusCode.NotFound, 404, "There is no such report to print.", TestDisplayName = "404")]
    [InlineData(HttpStatusCode.Forbidden, 403, "You may not print this report.", TestDisplayName = "403")]
    [InlineData(HttpStatusCode.Conflict, 409, "This report cannot print right now.", TestDisplayName = "409 with no body")]
    [InlineData(HttpStatusCode.InternalServerError, 502, "The report could not be made. Close this tab and try again.", TestDisplayName = "500")]
    public async Task GetAsync_ShouldAnswerWithWords_WhenTheApiRefuses(HttpStatusCode api, int status, string text)
    {
        // Arrange
        var response = _responses.Failed<HttpContent>(api);

        // Act
        var (context, body) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(status);
        body.ShouldBe(text);
        var log = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        log.Level.ShouldBe(LogLevel.Warning);
        log.Message.ShouldContain($"API status {(int)api}");
    }

    [Fact(DisplayName = "A conflict should show the API's reason")]
    public async Task GetAsync_ShouldShowTheReason_WhenItCannotPrint()
    {
        // Arrange
        var response = await _responses.ProblemAsync<HttpContent>(
            HttpStatusCode.Conflict, "Every squad must be scored first.");

        // Act
        var (context, body) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        body.ShouldBe("Every squad must be scored first.");
    }

    [Fact(DisplayName = "An ended session should sign the person out")]
    public async Task GetAsync_ShouldRedirectToLogout_WhenUnauthorized()
    {
        // Arrange
        var response = _responses.Failed<HttpContent>(HttpStatusCode.Unauthorized);

        // Act
        var (context, _) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().ShouldBe("/account/logout");
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A body that stops part way should answer 502 with words")]
    public async Task GetAsync_ShouldAnswer502_WhenTheBodyCannotBeRead()
    {
        // Arrange
        using var content = new BrokenContent();
        using var response = new StubApiResponse<HttpContent>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = content
        };

        // Act
        var (context, body) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status502BadGateway);
        body.ShouldStartWith("The report could not be made.");
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "A broken connection should answer 502 with words")]
    public async Task GetAsync_ShouldAnswer502_WhenTheCallFails()
    {
        // Arrange
        var api = new Mock<ITournamentReportsApi>(MockBehavior.Strict);
        api.Setup(a => a.PrintFinalsReportAsync(TournamentId, "cut-sheet", null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection reset."));

        // Act
        var (context, body) = await ExecuteAsync(api.Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status502BadGateway);
        body.ShouldStartWith("The report could not be made.");
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Theory(DisplayName = "The print address should carry the recap sheet's choices only when a round is chosen")]
    [InlineData(null, null, "")]
    [InlineData(32, true, "?round=32")]
    [InlineData(32, false, "?round=32&includeUndetermined=false")]
    public void Href_ShouldAddTheChoices(int? round, bool? includeUndetermined, string query)
    {
        // Arrange

        // Act
        var href = FinalsReportEndpoint.Href(TournamentId, "finals-recap-sheet", round, includeUndetermined);

        // Assert
        href.ShouldBe($"/tournaments/{TournamentId}/portal/reports/finals-recap-sheet/print{query}");
    }

    [Fact(DisplayName = "The recap sheet's choices should be passed to the API")]
    public async Task GetAsync_ShouldPassTheChoices()
    {
        // Arrange
        using var content = PdfContent("recap.pdf");
        using var response = new StubApiResponse<HttpContent>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = content
        };
        var api = new Mock<ITournamentReportsApi>(MockBehavior.Strict);
        api.Setup(a => a.PrintFinalsReportAsync(
                TournamentId, "finals-recap-sheet", 32, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        await using var body = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Response.Body = body;

        // Act
        var result = await FinalsReportEndpoint.GetAsync(
            new(TournamentId, "finals-recap-sheet", 32, false), api.Object, context, _logger,
            TestContext.Current.CancellationToken);
        await result.ExecuteAsync(context);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact(DisplayName = "The address should need the permission to print finals reports")]
    public async Task MapFinalsReport_ShouldRequirePrintFinalsReports()
    {
        // Arrange
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        builder.Services.AddRoutingCore().AddLogging();
        builder.Services.AddSingleton(new Mock<ITournamentReportsApi>(MockBehavior.Strict).Object);
        await using var app = builder.Build();

        // Act
        app.MapFinalsReport();

        // Assert
        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .ShouldHaveSingleItem();
        endpoint.Metadata.GetRequiredMetadata<IAuthorizeData>().Policy
            .ShouldBe(Permissions.PrintFinalsReports.PolicyName);
        endpoint.ShouldBeOfType<RouteEndpoint>().RoutePattern.RawText
            .ShouldBe("/tournaments/{Id}/portal/reports/{report}/print");
    }

    private sealed class BrokenContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            => throw new IOException("The stream ended early.");

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}