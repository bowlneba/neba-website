using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.UploadTournamentArtifactFile;

[UnitTest]
[Component("Tournaments")]
public sealed class UploadTournamentArtifactFileEndpointTests
{
    [Fact(DisplayName = "HandleAsync should stage the file in the private container")]
    public async Task HandleAsync_ShouldStageFileInPrivateContainer()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var file = new FormFile(Stream.Null, 0, 10, "File", "standings.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };
        var stored = TournamentArtifactFactory.CreateFile();
        var uri = new Uri("https://storage.example.com/bowlneba-private/standings.pdf");

        var staging = new Mock<IUploadStagingService>(MockBehavior.Strict);
        staging
            .Setup(s => s.StageUploadAsync(file, "bowlneba-private", "tournaments/artifacts", null, ct))
            .ReturnsAsync(stored);
        var storage = new Mock<IFileStorageService>(MockBehavior.Strict);
        storage.Setup(s => s.GetBlobUri(stored.Container, stored.Path)).Returns(uri);
        var endpoint = Factory.Create<UploadTournamentArtifactFileEndpoint>(staging.Object, storage.Object);

        // Act
        await endpoint.HandleAsync(new UploadTournamentArtifactFileRequest { File = file }, ct);

        // Assert
        endpoint.Response.Path.ShouldBe(stored.Path);
        endpoint.Response.FileName.ShouldBe("standings.pdf");
        endpoint.Response.Url.ShouldBe(uri);
    }
}
