using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.DownloadTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class DownloadTournamentArtifactEndpointTests
{
    private static DownloadTournamentArtifactEndpoint CreateEndpoint(ErrorOr<TournamentArtifactFileDto> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<DownloadTournamentArtifactQuery, ErrorOr<TournamentArtifactFileDto>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<DownloadTournamentArtifactQuery>(query => !query.IncludeStaffOnly
                    && query.ArtifactId == new TournamentArtifactId(TournamentArtifactIds.ValidArtifactId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<DownloadTournamentArtifactEndpoint>(
            context => context.Response.Body = new MemoryStream(), handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the file with its name and nosniff")]
    public async Task HandleAsync_ShouldSendFile_WhenFound()
    {
        // Arrange
        var file = TournamentArtifactFileDtoFactory.Create();
        var endpoint = CreateEndpoint(file);

        // Act
        await endpoint.HandleAsync(DownloadTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        var response = endpoint.HttpContext.Response;
        response.Headers.XContentTypeOptions.ToString().ShouldBe("nosniff");
        response.ContentType.ShouldBe("application/pdf");
        response.Headers.ContentDisposition.ToString().ShouldContain("Cut sheet.pdf");
        response.ContentLength.ShouldBe(3);
        ((MemoryStream)response.Body).ToArray().ShouldBe([1, 2, 3]);
        file.Content.CanRead.ShouldBeFalse("the storage stream holds a connection until it is closed");
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the file is not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenArtifactIsMissing()
    {
        // Arrange
        var endpoint = CreateEndpoint(
            TournamentArtifactErrors.NotFound(new TournamentArtifactId(TournamentArtifactIds.ValidArtifactId)));

        // Act
        await endpoint.HandleAsync(DownloadTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}