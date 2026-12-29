using System.Diagnostics;
using System.Text;

using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

using Neba.Api.Clock;
using Neba.Api.Telemetry;

namespace Neba.Api.Storage;

internal sealed class AzureBlobStorageService
    : IFileStorageService
{
    private const string StorageMetricsNamespace = "Neba.Storage";
    private const string StorageContainerTag = "storage.container";
    private const string StoragePathTag = "storage.path";
    private const string StorageDurationMsTag = "storage.duration_ms";
    private const string StorageFoundTag = "storage.found";
    private const string StorageSizeBytesTag = "storage.size_bytes";
    private const string StorageContentTypeTag = "storage.content_type";
    private const string DownloadOperation = "download";

    // Container naming already encodes public/private intent app-wide (e.g. "bowlneba-public"
    // vs "bowlneba-private") - anonymous blob-level read must be granted explicitly here since
    // CreateIfNotExistsAsync defaults to PublicAccessType.None, otherwise GetBlobUri returns a
    // URL that 404s for anonymous browser requests regardless of the container's name.
    private const string PublicContainerName = "bowlneba-public";

    private static readonly ActivitySource ActivitySource = new(StorageMetricsNamespace);

    private readonly BlobServiceClient _blobServiceClient;
    private readonly IStopwatchProvider _stopwatchProvider;
    private readonly ILogger<AzureBlobStorageService> _logger;

    public AzureBlobStorageService(
        BlobServiceClient blobServiceClient,
        IStopwatchProvider stopwatchProvider,
        ILogger<AzureBlobStorageService> logger)
    {
        ArgumentNullException.ThrowIfNull(blobServiceClient);
        ArgumentNullException.ThrowIfNull(stopwatchProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _blobServiceClient = blobServiceClient;
        _stopwatchProvider = stopwatchProvider;
        _logger = logger;
    }

    public async Task<bool> ExistsAsync(string container, string path, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("storage.exists", ActivityKind.Client);
        activity?.SetCodeAttributes(nameof(ExistsAsync), StorageMetricsNamespace);
        activity?.SetTag(StorageContainerTag, container);
        activity?.SetTag(StoragePathTag, path);

        var location = new BlobLocation(container, path);
        long startTimestamp = _stopwatchProvider.GetTimestamp();

        try
        {
            _logger.LogCheckingFileExists(location);

            var blobClient = GetBlobClient(container, path);
            bool exists = await blobClient.ExistsAsync(cancellationToken);

            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileExistsChecked(location, exists, durationMs.TotalMilliseconds);

            StorageMetrics.RecordOperationSuccess(container, "exists", durationMs.TotalMilliseconds);

            activity?.SetTag("storage.exists", exists);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return exists;
        }
        catch (Exception ex)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileExistsCheckFailed(ex, location);

            StorageMetrics.RecordOperationFailure(container, "exists", durationMs.TotalMilliseconds, ex.GetType().Name);

            activity?.SetExceptionTags(ex);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);

            throw;
        }
    }

    public async Task<FileContent?> GetFileAsync(string container, string path, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("storage.download", ActivityKind.Client);
        activity?.SetCodeAttributes(nameof(GetFileAsync), StorageMetricsNamespace);
        activity?.SetTag(StorageContainerTag, container);
        activity?.SetTag(StoragePathTag, path);

        var location = new BlobLocation(container, path);
        long startTimestamp = _stopwatchProvider.GetTimestamp();

        try
        {
            _logger.LogDownloadingFile(location);

            var blobClient = GetBlobClient(container, path);

            if (!await blobClient.ExistsAsync(cancellationToken))
            {
                var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

                _logger.LogFileNotFound(location);

                activity?.SetTag(StorageFoundTag, false);
                activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
                activity?.SetStatus(ActivityStatusCode.Ok);

                return null;
            }

            var result = await blobClient.DownloadContentAsync(cancellationToken);

            var storedFile = new FileContent
            {
                Content = result.Value.Content.ToString(),
                ContentType = result.Value.Details.ContentType,
                Metadata = result.Value.Details.Metadata
            };

            var finalDurationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDownloaded(location, storedFile.Content.Length, finalDurationMs.TotalMilliseconds);

            StorageMetrics.RecordOperationSuccess(container, DownloadOperation, finalDurationMs.TotalMilliseconds, storedFile.Content.Length);

            activity?.SetTag(StorageFoundTag, true);
            activity?.SetTag(StorageSizeBytesTag, storedFile.Content.Length);
            activity?.SetTag(StorageContentTypeTag, storedFile.ContentType);
            activity?.SetTag(StorageDurationMsTag, finalDurationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return storedFile;
        }
        catch (Exception ex)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDownloadFailed(ex, location);

            StorageMetrics.RecordOperationFailure(container, DownloadOperation, durationMs.TotalMilliseconds, ex.GetType().Name);

            activity?.SetExceptionTags(ex);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);

            throw;
        }
    }

    public async Task<BlobContentStream?> OpenReadAsync(string container, string path, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("storage.download", ActivityKind.Client);
        activity?.SetCodeAttributes(nameof(OpenReadAsync), StorageMetricsNamespace);
        activity?.SetTag(StorageContainerTag, container);
        activity?.SetTag(StoragePathTag, path);

        var location = new BlobLocation(container, path);
        long startTimestamp = _stopwatchProvider.GetTimestamp();

        try
        {
            _logger.LogDownloadingFile(location);

            var result = await GetBlobClient(container, path).DownloadStreamingAsync(cancellationToken: cancellationToken);
            var length = result.Value.Details.ContentLength;

            // The time to the first byte: the caller reads the rest.
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDownloaded(location, (int)length, durationMs.TotalMilliseconds);

            StorageMetrics.RecordOperationSuccess(container, DownloadOperation, durationMs.TotalMilliseconds, length);

            activity?.SetTag(StorageFoundTag, true);
            activity?.SetTag(StorageSizeBytesTag, length);
            activity?.SetTag(StorageContentTypeTag, result.Value.Details.ContentType);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return new BlobContentStream(result.Value.Content, length);
        }
        catch (RequestFailedException ex) when (ex.Status == StatusCodes.Status404NotFound)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileNotFound(location);

            activity?.SetTag(StorageFoundTag, false);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return null;
        }
        catch (Exception ex)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDownloadFailed(ex, location);

            StorageMetrics.RecordOperationFailure(container, DownloadOperation, durationMs.TotalMilliseconds, ex.GetType().Name);

            activity?.SetExceptionTags(ex);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);

            throw;
        }
    }

    public async Task<byte[]?> GetBytesAsync(string container, string path, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("storage.download", ActivityKind.Client);
        activity?.SetCodeAttributes(nameof(GetBytesAsync), StorageMetricsNamespace);
        activity?.SetTag(StorageContainerTag, container);
        activity?.SetTag(StoragePathTag, path);

        var location = new BlobLocation(container, path);
        long startTimestamp = _stopwatchProvider.GetTimestamp();

        try
        {
            _logger.LogDownloadingFile(location);

            var blobClient = GetBlobClient(container, path);

            if (!await blobClient.ExistsAsync(cancellationToken))
            {
                var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

                _logger.LogFileNotFound(location);

                activity?.SetTag(StorageFoundTag, false);
                activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
                activity?.SetStatus(ActivityStatusCode.Ok);

                return null;
            }

            var result = await blobClient.DownloadContentAsync(cancellationToken);

            var bytes = result.Value.Content.ToArray();

            var finalDurationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDownloaded(location, bytes.Length, finalDurationMs.TotalMilliseconds);

            StorageMetrics.RecordOperationSuccess(container, DownloadOperation, finalDurationMs.TotalMilliseconds, bytes.Length);

            activity?.SetTag(StorageFoundTag, true);
            activity?.SetTag(StorageSizeBytesTag, bytes.Length);
            activity?.SetTag(StorageContentTypeTag, result.Value.Details.ContentType);
            activity?.SetTag(StorageDurationMsTag, finalDurationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return bytes;
        }
        catch (Exception ex)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDownloadFailed(ex, location);

            StorageMetrics.RecordOperationFailure(container, DownloadOperation, durationMs.TotalMilliseconds, ex.GetType().Name);

            activity?.SetExceptionTags(ex);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);

            throw;
        }
    }

    public async Task UploadFileAsync(string container, string path, string content, string contentType, IDictionary<string, string> metadata, CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        await UploadFileCoreAsync(container, path, stream, contentType, metadata, cancellationToken);
    }

    public Task UploadFileAsync(string container, string path, Stream content, string contentType, IDictionary<string, string> metadata, CancellationToken cancellationToken)
        => UploadFileCoreAsync(container, path, content, contentType, metadata, cancellationToken);

    private async Task UploadFileCoreAsync(string container, string path, Stream content, string contentType, IDictionary<string, string> metadata, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("storage.upload", ActivityKind.Client);
        activity?.SetCodeAttributes(nameof(UploadFileAsync), StorageMetricsNamespace);
        activity?.SetTag(StorageContainerTag, container);
        activity?.SetTag(StoragePathTag, path);
        activity?.SetTag(StorageSizeBytesTag, content.Length);
        activity?.SetTag(StorageContentTypeTag, contentType);

        var location = new BlobLocation(container, path);
        long startTimestamp = _stopwatchProvider.GetTimestamp();

        try
        {
            _logger.LogUploadingFile(location, content.Length, contentType);

            var containerClient = _blobServiceClient.GetBlobContainerClient(container);
            var publicAccessType = container == PublicContainerName ? PublicAccessType.Blob : PublicAccessType.None;

            // Checking first avoids the "ContainerAlreadyExists" 409 that CreateIfNotExistsAsync
            // otherwise triggers - and the Azure SDK logs via its pipeline diagnostics - on every
            // single upload for the container's entire lifetime after its first creation.
            if (!await containerClient.ExistsAsync(cancellationToken))
            {
                await containerClient.CreateIfNotExistsAsync(publicAccessType, cancellationToken: cancellationToken);
            }

            // CreateIfNotExistsAsync only applies publicAccessType at creation time - it no-ops on a
            // container that already exists (e.g. one created before this access-type gating existed).
            // SetAccessPolicyAsync enforces the invariant unconditionally on every upload.
            await containerClient.SetAccessPolicyAsync(publicAccessType, cancellationToken: cancellationToken);

            var blobClient = containerClient.GetBlobClient(path);

            await blobClient.UploadAsync(
                content,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = contentType
                    },
                    Metadata = metadata
                },
                cancellationToken);

            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileUploaded(location, content.Length, durationMs.TotalMilliseconds);

            StorageMetrics.RecordOperationSuccess(container, "upload", durationMs.TotalMilliseconds, content.Length);

            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileUploadFailed(ex, location, content.Length);

            StorageMetrics.RecordOperationFailure(container, "upload", durationMs.TotalMilliseconds, ex.GetType().Name);

            activity?.SetExceptionTags(ex);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);

            throw;
        }
    }

    public async Task<bool> DeleteAsync(string container, string path, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("storage.delete", ActivityKind.Client);
        activity?.SetCodeAttributes(nameof(DeleteAsync), StorageMetricsNamespace);
        activity?.SetTag(StorageContainerTag, container);
        activity?.SetTag(StoragePathTag, path);

        var location = new BlobLocation(container, path);
        long startTimestamp = _stopwatchProvider.GetTimestamp();

        try
        {
            _logger.LogDeletingFile(location);

            var blobClient = GetBlobClient(container, path);
            var response = await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);

            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDeleted(location, durationMs.TotalMilliseconds);

            StorageMetrics.RecordOperationSuccess(container, "delete", durationMs.TotalMilliseconds);

            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return response.Value;
        }
        catch (Exception ex)
        {
            var durationMs = _stopwatchProvider.GetElapsedTime(startTimestamp);

            _logger.LogFileDeleteFailed(ex, location);

            StorageMetrics.RecordOperationFailure(container, "delete", durationMs.TotalMilliseconds, ex.GetType().Name);

            activity?.SetExceptionTags(ex);
            activity?.SetTag(StorageDurationMsTag, durationMs.TotalMilliseconds);

            throw;
        }
    }

    public Uri GetBlobUri(string container, string path)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(container);
        var blobClient = containerClient.GetBlobClient(path);

        return blobClient.Uri;
    }

    private BlobClient GetBlobClient(string container, string path)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(container);

        return containerClient.GetBlobClient(path);
    }
}

/// <summary>
/// Structured logging messages for Azure Blob Storage service operations.
/// </summary>
/// <remarks>
/// Uses LoggerMessage source generator for zero-allocation, high-performance logging.
/// All log methods are extension methods on ILogger for convenient usage.
/// </remarks>
internal static partial class AzureBlobStorageServiceLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Checking if file exists: {Location}")]
    public static partial void LogCheckingFileExists(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "File exists check completed: {Location} (exists: {Exists}, {DurationMs} ms)")]
    public static partial void LogFileExistsChecked(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location,
        bool exists,
        double durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to check if file exists: {Location}")]
    public static partial void LogFileExistsCheckFailed(
        this ILogger<AzureBlobStorageService> logger,
        Exception exception,
        [LogProperties] BlobLocation location);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Downloading file: {Location}")]
    public static partial void LogDownloadingFile(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "File not found: {Location}")]
    public static partial void LogFileNotFound(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "File downloaded successfully: {Location} ({SizeBytes} bytes, {DurationMs} ms)")]
    public static partial void LogFileDownloaded(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location,
        long sizeBytes,
        double durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to download file: {Location}")]
    public static partial void LogFileDownloadFailed(
        this ILogger<AzureBlobStorageService> logger,
        Exception exception,
        [LogProperties] BlobLocation location);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Uploading file: {Location} ({SizeBytes} bytes, content type: {ContentType})")]
    public static partial void LogUploadingFile(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location,
        long sizeBytes,
        string contentType);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "File uploaded successfully: {Location} ({SizeBytes} bytes, {DurationMs} ms)")]
    public static partial void LogFileUploaded(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location,
        long sizeBytes,
        double durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to upload file: {Location} ({SizeBytes} bytes)")]
    public static partial void LogFileUploadFailed(
        this ILogger<AzureBlobStorageService> logger,
        Exception exception,
        [LogProperties] BlobLocation location,
        long sizeBytes);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Deleting file: {Location}")]
    public static partial void LogDeletingFile(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "File deleted successfully: {Location} ({DurationMs} ms)")]
    public static partial void LogFileDeleted(
        this ILogger<AzureBlobStorageService> logger,
        [LogProperties] BlobLocation location,
        double durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to delete file: {Location}")]
    public static partial void LogFileDeleteFailed(
        this ILogger<AzureBlobStorageService> logger,
        Exception exception,
        [LogProperties] BlobLocation location);
}