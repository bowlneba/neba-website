using System.Net.Mime;

namespace Neba.Api.Features.Tournaments;

internal static class TournamentArtifactFiles
{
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
