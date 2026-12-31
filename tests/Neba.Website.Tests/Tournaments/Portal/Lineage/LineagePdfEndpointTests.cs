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
using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Lineage;

using Refit;
using Refit.Testing;

using ContentDisposition = System.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Tests.Tournaments.Portal.Lineage;

[UnitTest]
[Component("Website.Tournaments.Portal.LineagePdfEndpoint")]
public sealed class LineagePdfEndpointTests
{
    private const string TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4");

    private readonly FakeLogger<TournamentAreaCatalog> _logger = new();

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

    private static Mock<ILineageApi> Api(IApiResponse<HttpContent> response)
    {
        var api = new Mock<ILineageApi>(MockBehavior.Strict);
        api.Setup(a => a.PrintLineageAsync(TournamentId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        return api;
    }

    private async Task<(HttpContext Context, string Body)> ExecuteAsync(ILineageApi api)
    {
        await using var body = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Response.Body = body;

        var result = await LineagePdfEndpoint.GetAsync(
            TournamentId, true, api, context, _logger,
            TestContext.Current.CancellationToken);
        await result.ExecuteAsync(context);

        return (context, Encoding.ASCII.GetString(body.ToArray()));
    }

    [Fact(DisplayName = "The print link should carry the squad choice")]
    public void Href_ShouldCarryIncludeSquads()
    {
        // Arrange
        // Act
        var href = LineagePdfEndpoint.Href(TournamentId, includeSquads: false);

        // Assert
        href.ShouldBe($"/tournaments/{TournamentId}/portal/lineage/print?includeSquads=false");
    }

    [Theory(DisplayName = "The PDF should open in the tab, under the API's file name")]
    [InlineData("lineage-2027-01-09.pdf", "lineage-2027-01-09.pdf", TestDisplayName = "Named")]
    [InlineData(null, "lineage.pdf", TestDisplayName = "Unnamed")]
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
    [InlineData(HttpStatusCode.NotFound, 404, "This tournament was not found.", TestDisplayName = "404")]
    [InlineData(HttpStatusCode.Forbidden, 403, "You may not print this statement.", TestDisplayName = "403")]
    [InlineData(HttpStatusCode.Conflict, 409, "This tournament has no lineage statement.", TestDisplayName = "409")]
    [InlineData(HttpStatusCode.InternalServerError, 502, "The statement could not be made. Close this tab and try again.", TestDisplayName = "500")]
    public async Task GetAsync_ShouldAnswerWithWords_WhenTheApiRefuses(HttpStatusCode api, int status, string text)
    {
        // Arrange
        using var response = new StubApiResponse<HttpContent> { IsSuccessStatusCode = false, StatusCode = api };

        // Act
        var (context, body) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(status);
        body.ShouldBe(text);
        var log = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        log.Level.ShouldBe(LogLevel.Warning);
        log.Message.ShouldContain($"API status {(int)api}");
    }

    [Fact(DisplayName = "An ended session should sign the person out")]
    public async Task GetAsync_ShouldRedirectToLogout_WhenUnauthorized()
    {
        // Arrange
        using var response = new StubApiResponse<HttpContent>
        {
            IsSuccessStatusCode = false,
            StatusCode = HttpStatusCode.Unauthorized
        };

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
        body.ShouldStartWith("The statement could not be made.");
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "A broken connection should answer 502 with words")]
    public async Task GetAsync_ShouldAnswer502_WhenTheCallFails()
    {
        // Arrange
        var api = new Mock<ILineageApi>(MockBehavior.Strict);
        api.Setup(a => a.PrintLineageAsync(TournamentId, true, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection reset."));

        // Act
        var (context, body) = await ExecuteAsync(api.Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status502BadGateway);
        body.ShouldStartWith("The statement could not be made.");
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "The generated API client should hand back the PDF and its file name")]
    public async Task GeneratedClient_ShouldReturnTheContent()
    {
        // Arrange
        using var handler = new PdfHandler();
        var services = new ServiceCollection();
        services.AddRefitGeneratedClient<ILineageApi>()
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("https://api.test"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        // Act
        var (context, body) = await ExecuteAsync(provider.GetRequiredService<ILineageApi>());

        // Assert
        context.Response.Headers.ContentDisposition.ToString().ShouldStartWith("inline; filename=statement.pdf");
        body.ShouldBe("%PDF-1.4");
    }

    [Fact(DisplayName = "The address should need the permission to manage lineage")]
    public async Task MapLineagePdf_ShouldRequireManageLineage()
    {
        // Arrange
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        builder.Services.AddRoutingCore().AddLogging();
        builder.Services.AddSingleton(new Mock<ILineageApi>(MockBehavior.Strict).Object);
        await using var app = builder.Build();

        // Act
        app.MapLineagePdf();

        // Assert
        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .ShouldHaveSingleItem();
        endpoint.Metadata.GetRequiredMetadata<IAuthorizeData>().Policy.ShouldBe(Permissions.ManageLineage.PolicyName);
        endpoint.ShouldBeOfType<RouteEndpoint>().RoutePattern.RawText
            .ShouldBe("/tournaments/{Id}/portal/lineage/print");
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

    private sealed class PdfHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = PdfContent("statement.pdf") });
    }
}
