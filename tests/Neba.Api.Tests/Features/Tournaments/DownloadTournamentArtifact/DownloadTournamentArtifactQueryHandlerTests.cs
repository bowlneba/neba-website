using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;
using Neba.Api.Storage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.DownloadTournamentArtifact;

[IntegrationTest]
[Component("Tournaments")]
public sealed class DownloadTournamentArtifactQueryHandlerTests(AppDbContextFixture fixture)
    : TournamentArtifactDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    private readonly Mock<IFileStorageService> _storage = new(MockBehavior.Strict);

    private Task<ErrorOr.ErrorOr<TournamentArtifactFileDto>> DownloadAsync(
        TournamentId tournamentId, TournamentArtifactId artifactId, bool includeStaffOnly)
        => new DownloadTournamentArtifactQueryHandler(DbContext, _storage.Object).HandleAsync(
            new DownloadTournamentArtifactQuery
            {
                TournamentId = tournamentId,
                ArtifactId = artifactId,
                IncludeStaffOnly = includeStaffOnly
            },
            TestContext.Current.CancellationToken);

    private void SetupBytes(TournamentArtifact artifact, byte[]? bytes)
        => _storage
            .Setup(s => s.OpenReadAsync(artifact.File.Container, artifact.File.Path, TestContext.Current.CancellationToken))
            .ReturnsAsync(bytes is null ? null : new BlobContentStream(new MemoryStream(bytes), bytes.Length));

    [Fact(DisplayName = "HandleAsync should name the download from the content type, not the uploaded file")]
    public async Task HandleAsync_ShouldNameFileFromContentType()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id,
            file: TournamentArtifactFactory.CreateFile(path: "uploads/tournaments/artifacts/evil.html"));
        await SaveAsync(artifact);
        SetupBytes(artifact, [1]);

        // Act
        var result = await DownloadAsync(tournament.Id, artifact.Id, includeStaffOnly: false);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.FileName.ShouldBe("Cut sheet.pdf");
        result.Value.ContentType.ShouldBe("application/pdf");
    }

    [Fact(DisplayName = "HandleAsync should answer not found for a staff-only file without View")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStaffOnlyAndNotIncluded()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id, audience: ArtifactAudience.StaffOnly);
        await SaveAsync(artifact);

        // Act
        var result = await DownloadAsync(tournament.Id, artifact.Id, includeStaffOnly: false);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.NotFound(artifact.Id));
    }

    [Fact(DisplayName = "HandleAsync should give a staff-only file to a caller with View")]
    public async Task HandleAsync_ShouldReturnStaffOnlyFile_WhenIncluded()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id, audience: ArtifactAudience.StaffOnly);
        await SaveAsync(artifact);
        SetupBytes(artifact, [1]);

        // Act
        var result = await DownloadAsync(tournament.Id, artifact.Id, includeStaffOnly: true);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should answer not found for another tournament's artifact")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenArtifactBelongsToAnotherTournament()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id);
        await SaveAsync(artifact);

        // Act
        var result = await DownloadAsync(TournamentId.New(), artifact.Id, includeStaffOnly: true);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.NotFound(artifact.Id));
    }

    [Fact(DisplayName = "HandleAsync should answer not found when the blob is gone")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenBlobIsMissing()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id);
        await SaveAsync(artifact);
        SetupBytes(artifact, null);

        // Act
        var result = await DownloadAsync(tournament.Id, artifact.Id, includeStaffOnly: false);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.NotFound(artifact.Id));
    }
}