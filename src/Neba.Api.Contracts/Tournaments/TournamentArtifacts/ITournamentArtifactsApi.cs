using Refit;

namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>
/// The tournament artifact routes. Kept apart from ITournamentsApi, whose client retries POSTs and gives up too
/// soon for a large file.
/// </summary>
public interface ITournamentArtifactsApi
{
    /// <summary>Lists a tournament's artifacts, newest first.</summary>
    [Get("/tournaments/{tournamentId}/artifacts")]
    Task<IApiResponse<CollectionResponse<TournamentArtifactResponse>>> ListTournamentArtifactsAsync(
        string tournamentId, CancellationToken cancellationToken = default);

    /// <summary>Downloads one artifact's file.</summary>
    [Get("/tournaments/{tournamentId}/artifacts/{artifactId}/file")]
    Task<IApiResponse<HttpContent>> DownloadTournamentArtifactAsync(
        string tournamentId, string artifactId, CancellationToken cancellationToken = default);
}
