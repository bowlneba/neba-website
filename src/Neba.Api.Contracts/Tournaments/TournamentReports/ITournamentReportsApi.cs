using Refit;

namespace Neba.Api.Contracts.Tournaments.TournamentReports;

/// <summary>A tournament's finals reports. All for staff.</summary>
public interface ITournamentReportsApi
{
    /// <summary>Gets each finals report's state and saved copy.</summary>
    /// <param name="tournamentId">The tournament's ID.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    [Get("/tournaments/{tournamentId}/reports")]
    Task<IApiResponse<CollectionResponse<TournamentReportResponse>>> ListFinalsReportsAsync(
        string tournamentId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets one finals report as a PDF.</summary>
    /// <param name="tournamentId">The tournament's ID.</param>
    /// <param name="report">The report: cut-sheet, bracket or finals-recap-sheet.</param>
    /// <param name="round">For recap sheets: how many are left when the round starts. Null for the first round.</param>
    /// <param name="includeUndetermined">For recap sheets: whether to print sheets still waiting on a name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    [Get("/tournaments/{tournamentId}/reports/{report}")]
    Task<IApiResponse<HttpContent>> PrintFinalsReportAsync(
        string tournamentId,
        string report,
        [Query] int? round = null,
        [Query] bool? includeUndetermined = null,
        CancellationToken cancellationToken = default);

    /// <summary>Makes or remakes a report's public copy.</summary>
    /// <param name="tournamentId">The tournament's ID.</param>
    /// <param name="report">The report: cut-sheet or bracket.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    [Put("/tournaments/{tournamentId}/reports/{report}/saved-copy")]
    Task<IApiResponse<SavedReportResponse>> SaveFinalsReportAsync(
        string tournamentId,
        string report,
        CancellationToken cancellationToken = default);
}
