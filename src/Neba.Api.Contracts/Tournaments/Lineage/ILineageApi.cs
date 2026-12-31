using Refit;

namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>A tournament's lineage statement, for staff.</summary>
public interface ILineageApi
{
    /// <summary>Gets the statement.</summary>
    [Get("/tournaments/{tournamentId}/lineage")]
    Task<IApiResponse<LineageResponse>> GetLineageAsync(string tournamentId, CancellationToken cancellationToken = default);

    /// <summary>Saves the rate, donation and typed finals games.</summary>
    [Put("/tournaments/{tournamentId}/lineage")]
    Task<IApiResponse> SetLineageAmountsAsync(
        string tournamentId, [Body] SetLineageAmountsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Saves the figures and the PDF as the official statement.</summary>
    [Put("/tournaments/{tournamentId}/lineage/official")]
    Task<IApiResponse> MakeLineageOfficialAsync(
        string tournamentId, [Body] MakeLineageOfficialRequest request, CancellationToken cancellationToken = default);

    /// <summary>Prints the live figures; stores nothing.</summary>
    [Get("/tournaments/{tournamentId}/lineage/pdf")]
    Task<IApiResponse<HttpContent>> PrintLineageAsync(
        string tournamentId, [Query] bool? includeSquads = null, CancellationToken cancellationToken = default);
}
