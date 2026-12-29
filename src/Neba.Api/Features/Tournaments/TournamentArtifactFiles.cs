using System.Net.Mime;

using Neba.Api.Features.Storage.Domain;

namespace Neba.Api.Features.Tournaments;

internal static class TournamentArtifactFiles
{
    public const string Container = "bowlneba-private";
    public const string Folder = "tournaments/artifacts";

    public static readonly IReadOnlySet<string> AllowedContentTypes = new HashSet<string>
    {
        MediaTypeNames.Application.Pdf,
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        MediaTypeNames.Image.Jpeg,
        MediaTypeNames.Image.Png,
        MediaTypeNames.Image.Webp,
        MediaTypeNames.Image.Gif
    };

    /// <summary>
    /// True for a file the artifact upload staged, of an allowed type. The website serves these files from its own
    /// address and Add takes the details from the caller, so anything else could be a public or a runnable file.
    /// </summary>
    public static bool IsArtifactUpload(StoredFile file)
        => file.Container == Container
            && file.Path.StartsWith($"uploads/{Folder}/", StringComparison.Ordinal)
            && AllowedContentTypes.Contains(file.ContentType);

    /// <summary>
    /// The download's extension, from the stored content type. Never from the uploaded file name, which could
    /// name a web page or a program.
    /// </summary>
    public static string ExtensionFor(string contentType)
        => contentType switch
        {
            MediaTypeNames.Application.Pdf => ".pdf",
            "application/msword" => ".doc",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ".docx",
            "application/vnd.ms-excel" => ".xls",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => ".xlsx",
            MediaTypeNames.Image.Jpeg => ".jpg",
            MediaTypeNames.Image.Png => ".png",
            MediaTypeNames.Image.Webp => ".webp",
            MediaTypeNames.Image.Gif => ".gif",
            _ => string.Empty
        };
}
