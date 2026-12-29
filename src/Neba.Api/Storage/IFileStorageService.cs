namespace Neba.Api.Storage;


/// <summary>
/// Service for storing and retrieving files from Azure Blob Storage.
/// </summary>
/// <remarks>
/// Files are the storage representation of any content within NEBA, regardless of origin.
/// See docs/ubiquitous-language.md for the formal definition of "File" in the NEBA domain.
/// </remarks>
internal interface IFileStorageService
{
    /// <summary>
    /// Checks whether a file exists in the specified container.
    /// </summary>
    /// <param name="container">
    /// The storage container name (e.g., "bowlneba-private").
    /// </param>
    /// <param name="path">
    /// The blob path within the container.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancellation token for async operation.
    /// </param>
    /// <returns>
    /// <c>true</c> if the file exists; otherwise, <c>false</c>.
    /// </returns>
    Task<bool> ExistsAsync(string container, string path, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves a file's content and metadata from the specified container.
    /// </summary>
    /// <param name="container">
    /// The storage container name.
    /// </param>
    /// <param name="path">
    /// The blob path within the container.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancellation token for async operation.
    /// </param>
    /// <returns>
    /// The file content and metadata, or <c>null</c> if the file does not exist.
    /// </returns>
    Task<FileContent?> GetFileAsync(string container, string path, CancellationToken cancellationToken);

    /// <summary>
    /// A file's bytes, for content that is not text, such as an image.
    /// </summary>
    /// <param name="container">The storage container name.</param>
    /// <param name="path">The blob path within the container.</param>
    /// <param name="cancellationToken">Cancellation token for async operation.</param>
    /// <returns>The bytes, or <c>null</c> if the file does not exist.</returns>
    Task<byte[]?> GetBytesAsync(string container, string path, CancellationToken cancellationToken);

    /// <summary>
    /// Uploads content as a file to the specified container.
    /// </summary>
    /// <param name="container">
    /// The storage container name.
    /// </param>
    /// <param name="path">
    /// The blob path within the container.
    /// </param>
    /// <param name="content">
    /// The file content.
    /// </param>
    /// <param name="contentType">
    /// The MIME content type (e.g., "text/html").
    /// </param>
    /// <param name="metadata">
    /// Key-value metadata to associate with the file.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancellation token for async operation.
    /// </param>
    Task UploadFileAsync(
        string container,
        string path,
        string content,
        string contentType,
        IDictionary<string, string> metadata,
        CancellationToken cancellationToken);

    /// <summary>
    /// Uploads a stream's content as a file to the specified container.
    /// </summary>
    /// <param name="container">
    /// The storage container name.
    /// </param>
    /// <param name="path">
    /// The blob path within the container.
    /// </param>
    /// <param name="content">
    /// The file content stream. Not buffered into memory.
    /// </param>
    /// <param name="contentType">
    /// The MIME content type (e.g., "image/png").
    /// </param>
    /// <param name="metadata">
    /// Key-value metadata to associate with the file.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancellation token for async operation.
    /// </param>
    Task UploadFileAsync(
        string container,
        string path,
        Stream content,
        string contentType,
        IDictionary<string, string> metadata,
        CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a file from the specified container if it exists.
    /// </summary>
    /// <param name="container">
    /// The storage container name.
    /// </param>
    /// <param name="path">
    /// The blob path within the container.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancellation token for async operation.
    /// </param>
    /// <returns>
    /// <c>true</c> if the blob was deleted; <c>false</c> if it did not exist.
    /// </returns>
    /// <summary>
    /// Opens a file for reading without loading it into memory. The caller disposes the stream.
    /// </summary>
    /// <returns>The stream and the blob's length, or null when the file does not exist.</returns>
    Task<BlobContentStream?> OpenReadAsync(string container, string path, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(string container, string path, CancellationToken cancellationToken);

    /// <summary>
    /// Gets the URI of a blob in the specified container and path.
    /// </summary>
    /// <param name="container">
    /// The storage container name.
    /// </param>
    /// <param name="path">
    /// The blob path within the container.
    /// </param>
    /// <returns>
    /// The URI of the blob.
    /// </returns>
    Uri GetBlobUri(string container, string path);

}