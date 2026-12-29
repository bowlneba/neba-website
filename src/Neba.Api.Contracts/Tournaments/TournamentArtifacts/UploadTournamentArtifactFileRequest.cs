using Microsoft.AspNetCore.Http;

namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>A file to stage ahead of adding it as a tournament artifact.</summary>
public sealed record UploadTournamentArtifactFileRequest
{
    /// <summary>The file.</summary>
    public required IFormFile File { get; init; }
}
