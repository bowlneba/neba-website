using System.Globalization;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Website.Server.Tournaments;

/// <summary>How a tournament artifact's category, type and size read on a page.</summary>
internal static class ArtifactText
{
    /// <summary>The order categories are listed in.</summary>
    public static IReadOnlyList<string> CategoryOrder { get; } =
        [ArtifactCategoryNames.Results, ArtifactCategoryNames.Financial, ArtifactCategoryNames.Usbc];

    /// <summary>For example "PDF, 312 KB".</summary>
    public static string TypeAndSize(TournamentArtifactResponse artifact)
        => TypeName(artifact.ContentType) + ", " + Size(artifact.SizeInBytes);

    /// <summary>The Material symbol for a content type.</summary>
    public static string Icon(string contentType)
        => TypeName(contentType) switch
        {
            "Excel" => "table",
            "JPEG" or "PNG" or "GIF" or "WebP" => "image",
            _ => "description"
        };

    private static string TypeName(string contentType)
        => contentType switch
        {
            "application/pdf" => "PDF",
            "application/msword" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => "Word",
            "application/vnd.ms-excel" or "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => "Excel",
            "image/jpeg" => "JPEG",
            "image/png" => "PNG",
            "image/gif" => "GIF",
            "image/webp" => "WebP",
            _ => "File"
        };

    private static string Size(long bytes)
        => bytes >= 1024 * 1024
            ? (bytes / (1024d * 1024d)).ToString("0.#", CultureInfo.InvariantCulture) + " MB"
            : Math.Max(1, bytes / 1024).ToString(CultureInfo.InvariantCulture) + " KB";
}
