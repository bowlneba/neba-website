namespace Neba.Api.Storage;

/// <summary>A blob's bytes as they arrive from storage, and how many there are.</summary>
internal sealed record BlobContentStream(Stream Content, long Length);