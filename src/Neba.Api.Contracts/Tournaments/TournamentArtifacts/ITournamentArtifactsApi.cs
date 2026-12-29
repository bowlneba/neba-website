using Neba.Api.Contracts.Uploads;

using Refit;

namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>
/// The tournament artifact routes. Kept apart from ITournamentsApi, whose client retries POSTs and gives up too
/// soon for a large file.
/// </summary>
public interface ITournamentArtifactsApi
{
    /// <summary>Stages a file ahead of adding it.</summary>
    [Multipart]
    [Post("/tournaments/artifacts/files")]
    Task<IApiResponse<UploadedFileResponse>> UploadTournamentArtifactFileAsync(
        [AliasAs("File")] StreamPart file, CancellationToken cancellationToken = default);

    /// <summary>Adds a staged file to a tournament.</summary>
    [Post("/tournaments/{tournamentId}/artifacts")]
    Task<IApiResponse<AddedTournamentArtifactResponse>> AddTournamentArtifactAsync(
        string tournamentId, [Body] AddTournamentArtifactRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lists a tournament's artifacts, newest first.</summary>
    [Get("/tournaments/{tournamentId}/artifacts")]
    Task<IApiResponse<CollectionResponse<TournamentArtifactResponse>>> ListTournamentArtifactsAsync(
        string tournamentId, CancellationToken cancellationToken = default);

    /// <summary>Downloads one artifact's file.</summary>
    [Get("/tournaments/{tournamentId}/artifacts/{artifactId}/file")]
    Task<IApiResponse<HttpContent>> DownloadTournamentArtifactAsync(
        string tournamentId, string artifactId, CancellationToken cancellationToken = default);

    /// <summary>Changes an artifact's name, category, audience or squad.</summary>
    [Put("/tournaments/{tournamentId}/artifacts/{artifactId}")]
    Task<IApiResponse> EditTournamentArtifactAsync(
        string tournamentId, string artifactId, [Body] EditTournamentArtifactRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes an artifact and its file.</summary>
    [Delete("/tournaments/{tournamentId}/artifacts/{artifactId}")]
    Task<IApiResponse> DeleteTournamentArtifactAsync(
        string tournamentId, string artifactId, CancellationToken cancellationToken = default);
}
