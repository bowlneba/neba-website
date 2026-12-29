using System.Net;
using System.Net.Http.Headers;
using System.Text;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments;

using Refit;
using Refit.Testing;

using ContentDisposition = System.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments")]
public sealed class ArtifactFileEndpointTests
{
    private const string TournamentId = TournamentArtifactIds.ValidTournamentId;
    private const string ArtifactId = TournamentArtifactIds.ValidArtifactId;

    private readonly FakeLogger<ArtifactFileMarker> _logger = new();

    private static ByteArrayContent Content(string type, string? fileName)
    {
        var content = new ByteArrayContent(Encoding.ASCII.GetBytes("bytes"));
        content.Headers.ContentType = new MediaTypeHeaderValue(type);
        if (fileName is not null)
        {
            content.Headers.ContentDisposition = new ContentDisposition("attachment") { FileName = $"\"{fileName}\"" };
        }

        return content;
    }

    private static Mock<ITournamentArtifactsApi> Api(IApiResponse<HttpContent> response)
    {
        var api = new Mock<ITournamentArtifactsApi>(MockBehavior.Strict);
        api.Setup(a => a.DownloadTournamentArtifactAsync(TournamentId, ArtifactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        return api;
    }

    private async Task<(HttpContext Context, string Body)> ExecuteAsync(ITournamentArtifactsApi api)
    {
        await using var body = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Response.Body = body;

        var result = await ArtifactFileEndpoint.GetAsync(
            TournamentId, ArtifactId, api, context, _logger, TestContext.Current.CancellationToken);
        await result.ExecuteAsync(context);

        return (context, Encoding.ASCII.GetString(body.ToArray()));
    }

    [Theory(DisplayName = "PDF and images should open in the tab, and everything else should download")]
    [InlineData("application/pdf", "inline", TestDisplayName = "PDF")]
    [InlineData("image/png", "inline", TestDisplayName = "Image")]
    [InlineData("application/vnd.ms-excel", "attachment", TestDisplayName = "Excel")]
    public async Task GetAsync_ShouldChooseDispositionByType(string type, string disposition)
    {
        // Arrange
        using var content = Content(type, "Cut sheet.pdf");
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
        context.Response.ContentType.ShouldBe(type);
        context.Response.Headers.ContentDisposition.ToString().ShouldStartWith($"{disposition}; filename=\"Cut sheet.pdf\"");
        context.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        context.Response.Headers.XContentTypeOptions.ToString().ShouldBe("nosniff");
        context.Response.ContentLength.ShouldBe(5);
        body.ShouldBe("bytes");
    }

    [Theory(DisplayName = "Each failure should answer with words")]
    [InlineData(HttpStatusCode.NotFound, 404, "This file is not available.", TestDisplayName = "404")]
    [InlineData(HttpStatusCode.InternalServerError, 502, "The file could not be opened. Close this tab and try again.", TestDisplayName = "500")]
    public async Task GetAsync_ShouldAnswerWithWords_WhenTheApiRefuses(HttpStatusCode api, int status, string text)
    {
        // Arrange
        using var response = new StubApiResponse<HttpContent> { IsSuccessStatusCode = false, StatusCode = api };

        // Act
        var (context, body) = await ExecuteAsync(Api(response).Object);

        // Assert
        context.Response.StatusCode.ShouldBe(status);
        body.ShouldBe(text);
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "A broken connection should answer 502 with words")]
    public async Task GetAsync_ShouldAnswer502_WhenTheCallFails()
    {
        // Arrange
        var api = new Mock<ITournamentArtifactsApi>(MockBehavior.Strict);
        api.Setup(a => a.DownloadTournamentArtifactAsync(TournamentId, ArtifactId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection reset."));

        // Act
        var (context, body) = await ExecuteAsync(api.Object);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status502BadGateway);
        body.ShouldStartWith("The file could not be opened.");
    }

    [Fact(DisplayName = "Href should escape the IDs")]
    public void Href_ShouldEscapeIds()
    {
        // Arrange

        // Act
        var href = ArtifactFileEndpoint.Href("a b", "c/d");

        // Assert
        href.ShouldBe("/tournaments/a%20b/artifacts/c%2Fd/file");
    }
}