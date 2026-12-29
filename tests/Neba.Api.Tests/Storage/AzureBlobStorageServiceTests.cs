using Azure;

using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Clock;
using Neba.Api.Storage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Storage;

namespace Neba.Api.Tests.Storage;

[IntegrationTest]
[Component("Storage")]
[Collection<AzuriteFixture>]
public sealed class AzureBlobStorageServiceTests : IClassFixture<AzuriteFixture>
{
    private readonly AzureBlobStorageService _sut;
    private readonly FakeLogger<AzureBlobStorageService> _logger;
    private readonly BlobServiceClient _blobServiceClient;

    public AzureBlobStorageServiceTests(AzuriteFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        _logger = new FakeLogger<AzureBlobStorageService>();
        _blobServiceClient = fixture.BlobServiceClient;
        _sut = new AzureBlobStorageService(
            _blobServiceClient,
            new StopwatchProvider(),
            _logger);
    }

    private static string UniqueContainer() => $"test-{Guid.NewGuid():N}";

    [Fact(DisplayName = "ExistsAsync should return false when file does not exist")]
    public async Task ExistsAsync_ReturnsFalse_WhenFileDoesNotExist()
    {
        // Arrange
        var container = UniqueContainer();

        // Act
        var result = await _sut.ExistsAsync(container, "nonexistent.txt", CancellationToken.None);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "ExistsAsync should return true after file is uploaded")]
    public async Task ExistsAsync_ReturnsTrue_AfterFileIsUploaded()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "test-file.txt";

        await _sut.UploadFileAsync(
            container,
            path,
            FileContentFactory.ValidContent,
            FileContentFactory.ValidContentType,
            new Dictionary<string, string>(FileContentFactory.ValidMetadata),
            CancellationToken.None);

        // Act
        var result = await _sut.ExistsAsync(container, path, CancellationToken.None);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "GetFileAsync should return null when file does not exist")]
    public async Task GetFileAsync_ReturnsNull_WhenFileDoesNotExist()
    {
        // Arrange
        var container = UniqueContainer();

        // Act
        var result = await _sut.GetFileAsync(container, "nonexistent.txt", CancellationToken.None);

        // Assert
        result.ShouldBeNull();
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Warning);
    }

    [Fact(DisplayName = "GetFileAsync should return content and metadata after upload")]
    public async Task GetFileAsync_ReturnsStoredFile_AfterUpload()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "test-file.html";
        const string content = "<h1>Test</h1>";
        const string contentType = "text/html";
        var metadata = new Dictionary<string, string> { ["Source"] = "GoogleDrive" };

        await _sut.UploadFileAsync(container, path, content, contentType, metadata, CancellationToken.None);

        // Act
        var result = await _sut.GetFileAsync(container, path, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Content.ShouldBe(content);
        result.ContentType.ShouldBe(contentType);
        result.Metadata.ShouldContainKeyAndValue("Source", "GoogleDrive");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("uploaded"));
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("downloaded"));
    }

    [Fact(DisplayName = "GetBytesAsync should return the uploaded bytes unchanged")]
    public async Task GetBytesAsync_ReturnsSameBytes_AfterUpload()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "logo.png";
        // Bytes that are not valid UTF-8, which reading as text would damage.
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x00, 0xFF, 0xFE, 0x80];
        await using var stream = new MemoryStream(content);
        await _sut.UploadFileAsync(container, path, stream, "image/png", new Dictionary<string, string>(), CancellationToken.None);

        // Act
        var result = await _sut.GetBytesAsync(container, path, CancellationToken.None);

        // Assert
        result.ShouldBe(content);
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("downloaded"));
    }

    [Fact(DisplayName = "GetBytesAsync should return null when file does not exist")]
    public async Task GetBytesAsync_ReturnsNull_WhenFileDoesNotExist()
    {
        // Arrange
        var container = UniqueContainer();

        // Act
        var result = await _sut.GetBytesAsync(container, "nonexistent.png", CancellationToken.None);

        // Assert
        result.ShouldBeNull();
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Message.Contains("nonexistent.png") && l.Message.Contains("not found"));
    }

    [Fact(DisplayName = "GetBytesAsync should log and pass on a failed download")]
    public async Task GetBytesAsync_ShouldLogAndThrow_WhenDownloadFails()
    {
        // Arrange
        // Storage refuses capitals in a container name.
        const string container = "Not-A-Container";

        // Act
        var act = () => _sut.GetBytesAsync(container, "logo.png", CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<RequestFailedException>();
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error && l.Message.Contains(container));
    }

    [Fact(DisplayName = "OpenReadAsync should stream the uploaded bytes and give their length")]
    public async Task OpenReadAsync_ShouldReturnBytesAndLength_AfterUpload()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "results.pdf";
        byte[] content = [0x25, 0x50, 0x44, 0x46, 0x00, 0xFF];
        await using var upload = new MemoryStream(content);
        await _sut.UploadFileAsync(container, path, upload, "application/pdf", new Dictionary<string, string>(), CancellationToken.None);

        // Act
        var result = await _sut.OpenReadAsync(container, path, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Length.ShouldBe(content.Length);
        await using var stream = result.Content;
        await using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, TestContext.Current.CancellationToken);
        copy.ToArray().ShouldBe(content);
    }

    [Fact(DisplayName = "OpenReadAsync should return null when file does not exist")]
    public async Task OpenReadAsync_ShouldReturnNull_WhenFileDoesNotExist()
    {
        // Arrange
        var container = UniqueContainer();

        // Act
        var result = await _sut.OpenReadAsync(container, "nonexistent.pdf", CancellationToken.None);

        // Assert
        result.ShouldBeNull();
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Message.Contains("not found"));
    }

    [Fact(DisplayName = "OpenReadAsync should log and pass on a failed download")]
    public async Task OpenReadAsync_ShouldLogAndThrow_WhenDownloadFails()
    {
        // Arrange
        // Storage refuses capitals in a container name.
        const string container = "Not-A-Container";

        // Act
        var act = () => _sut.OpenReadAsync(container, "results.pdf", CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<RequestFailedException>();
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error && l.Message.Contains(container));
    }

    [Fact(DisplayName = "UploadFileAsync should create container if it does not exist")]
    public async Task UploadFileAsync_CreatesContainer_WhenItDoesNotExist()
    {
        // Arrange
        var container = UniqueContainer();

        // Act & Assert — should not throw
        await Should.NotThrowAsync(() => _sut.UploadFileAsync(
            container,
            "new-file.txt",
            FileContentFactory.ValidContent,
            FileContentFactory.ValidContentType,
            new Dictionary<string, string>(FileContentFactory.ValidMetadata),
            CancellationToken.None));
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("uploaded"));
    }

    [Fact(DisplayName = "UploadFileAsync should overwrite existing file")]
    public async Task UploadFileAsync_OverwritesExistingFile()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "overwrite-me.txt";

        await _sut.UploadFileAsync(
            container, path, "original", "text/plain",
            new Dictionary<string, string>(), CancellationToken.None);

        // Act
        await _sut.UploadFileAsync(
            container, path, "updated", "text/plain",
            new Dictionary<string, string>(), CancellationToken.None);

        // Assert
        var result = await _sut.GetFileAsync(container, path, CancellationToken.None);
        result.ShouldNotBeNull();
        result.Content.ShouldBe("updated");
    }

    [Fact(DisplayName = "GetFileAsync should preserve multiple metadata entries")]
    public async Task GetFileAsync_PreservesMultipleMetadataEntries()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "metadata-test.txt";
        var metadata = new Dictionary<string, string>
        {
            ["Author"] = "TestUser",
            ["LastUpdatedUtc"] = "2026-02-16T00:00:00Z",
            ["Source"] = "GoogleDrive"
        };

        await _sut.UploadFileAsync(
            container, path, FileContentFactory.ValidContent,
            FileContentFactory.ValidContentType, metadata, CancellationToken.None);

        // Act
        var result = await _sut.GetFileAsync(container, path, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Metadata.Count.ShouldBe(3);
        result.Metadata.ShouldContainKeyAndValue("Author", "TestUser");
        result.Metadata.ShouldContainKeyAndValue("LastUpdatedUtc", "2026-02-16T00:00:00Z");
        result.Metadata.ShouldContainKeyAndValue("Source", "GoogleDrive");
    }

    [Fact(DisplayName = "UploadFileAsync should upload content from a stream")]
    public async Task UploadFileAsync_ShouldUploadContent_FromStream()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "stream-upload.txt";
        const string content = "stream content";
        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));

        // Act
        await _sut.UploadFileAsync(
            container,
            path,
            stream,
            "text/plain",
            new Dictionary<string, string>(FileContentFactory.ValidMetadata),
            CancellationToken.None);

        // Assert
        var result = await _sut.GetFileAsync(container, path, CancellationToken.None);
        result.ShouldNotBeNull();
        result.Content.ShouldBe(content);
        result.ContentType.ShouldBe("text/plain");
    }

    [Fact(DisplayName = "UploadFileAsync should grant anonymous blob-level read access when the container is bowlneba-public")]
    public async Task UploadFileAsync_ShouldGrantAnonymousBlobAccess_WhenContainerIsBowlnebaPublic()
    {
        // Arrange - the exact, fixed container name AzureBlobStorageService gates its public-access
        // branch on (see its PublicContainerName constant); intentionally not UniqueContainer(), since
        // the whole point is to exercise the name-matched branch. This container is shared with the
        // other bowlneba-public tests below - safe only because [Collection<AzuriteFixture>] serializes
        // every test against this fixture. The uploaded blob is deleted afterward so no test artifact
        // is left behind for a future bowlneba-public test to trip over.
        const string container = "bowlneba-public";
        const string path = "public-file.txt";

        try
        {
            // Act
            await _sut.UploadFileAsync(
                container,
                path,
                FileContentFactory.ValidContent,
                FileContentFactory.ValidContentType,
                new Dictionary<string, string>(FileContentFactory.ValidMetadata),
                CancellationToken.None);

            // Assert
            var containerClient = _blobServiceClient.GetBlobContainerClient(container);
            var properties = await containerClient.GetPropertiesAsync(cancellationToken: TestContext.Current.CancellationToken);
            properties.Value.PublicAccess.ShouldBe(PublicAccessType.Blob);
            _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("uploaded"));
        }
        finally
        {
            await _sut.DeleteAsync(container, path, TestContext.Current.CancellationToken);
        }
    }

    [Fact(DisplayName = "UploadFileAsync should upgrade an already-existing bowlneba-public container to anonymous blob access")]
    public async Task UploadFileAsync_ShouldUpgradeExistingContainer_WhenContainerIsBowlnebaPublicButNotYetPublic()
    {
        // Arrange - simulate the real-world case: bowlneba-public already exists with the SDK's
        // default (private) access, as it would if it were created before public-access gating
        // existed. CreateIfNotExistsAsync alone would silently no-op on this container. Shares the
        // fixed bowlneba-public container name with the sibling test above - see its comment for why
        // that's safe - and restores the container to None afterward so it doesn't leak state.
        const string container = "bowlneba-public";
        var containerClient = _blobServiceClient.GetBlobContainerClient(container);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: TestContext.Current.CancellationToken);

        try
        {
            // Act
            await _sut.UploadFileAsync(
                container,
                "public-file-existing.txt",
                FileContentFactory.ValidContent,
                FileContentFactory.ValidContentType,
                new Dictionary<string, string>(FileContentFactory.ValidMetadata),
                CancellationToken.None);

            // Assert
            var properties = await containerClient.GetPropertiesAsync(cancellationToken: TestContext.Current.CancellationToken);
            properties.Value.PublicAccess.ShouldBe(PublicAccessType.Blob);
            _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("uploaded"));
        }
        finally
        {
            await containerClient.SetAccessPolicyAsync(PublicAccessType.None, cancellationToken: TestContext.Current.CancellationToken);
        }
    }

    [Fact(DisplayName = "UploadFileAsync should not grant anonymous access to containers other than bowlneba-public")]
    public async Task UploadFileAsync_ShouldNotGrantAnonymousAccess_WhenContainerIsNotBowlnebaPublic()
    {
        // Arrange
        var container = UniqueContainer();

        // Act
        await _sut.UploadFileAsync(
            container,
            "private-file.txt",
            FileContentFactory.ValidContent,
            FileContentFactory.ValidContentType,
            new Dictionary<string, string>(FileContentFactory.ValidMetadata),
            CancellationToken.None);

        // Assert
        var containerClient = _blobServiceClient.GetBlobContainerClient(container);
        var properties = await containerClient.GetPropertiesAsync(cancellationToken: TestContext.Current.CancellationToken);
        properties.Value.PublicAccess.ShouldBe(PublicAccessType.None);
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("uploaded"));
    }

    [Fact(DisplayName = "GetBlobUri should return URI containing container and path")]
    public void GetBlobUri_ReturnsUri_ContainingContainerAndPath()
    {
        // Arrange
        const string container = "my-container";
        const string path = "folder/my-file.txt";

        // Act
        var result = _sut.GetBlobUri(container, path);

        // Assert
        result.ShouldNotBeNull();
        result.AbsoluteUri.ShouldContain(container);
        result.AbsoluteUri.ShouldContain("folder/my-file.txt");
    }

    [Fact(DisplayName = "DeleteAsync should not throw when file does not exist")]
    public Task DeleteAsync_ShouldNotThrow_WhenFileDoesNotExist()
    {
        // Arrange
        var container = UniqueContainer();

        // Act & Assert — should not throw
        return

        // Act & Assert — should not throw
        Should.NotThrowAsync(() => _sut.DeleteAsync(container, "nonexistent.txt", CancellationToken.None));
    }

    [Fact(DisplayName = "DeleteAsync should remove file so it no longer exists")]
    public async Task DeleteAsync_ShouldRemoveFile_WhenFileExists()
    {
        // Arrange
        var container = UniqueContainer();
        const string path = "delete-me.html";

        await _sut.UploadFileAsync(
            container,
            path,
            FileContentFactory.ValidContent,
            FileContentFactory.ValidContentType,
            new Dictionary<string, string>(FileContentFactory.ValidMetadata),
            CancellationToken.None);

        // Act
        await _sut.DeleteAsync(container, path, CancellationToken.None);

        // Assert
        var exists = await _sut.ExistsAsync(container, path, CancellationToken.None);
        exists.ShouldBeFalse();
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Information && l.Message.Contains("deleted"));
    }
}