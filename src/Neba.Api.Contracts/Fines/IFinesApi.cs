using Refit;

using Neba.Api.Contracts.Fines.CreateFineTemplate;
using Neba.Api.Contracts.Fines.EditFine;
using Neba.Api.Contracts.Fines.GetFineCounts;
using Neba.Api.Contracts.Fines.GiveFine;
using Neba.Api.Contracts.Fines.ListFineTemplates;
using Neba.Api.Contracts.Fines.ListRegisteredBowlers;
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Fines.UpdateFineTemplate;
using Neba.Api.Contracts.Fines.WaiveFine;

namespace Neba.Api.Contracts.Fines;

/// <summary>Defines the fines API contract.</summary>
public interface IFinesApi
{
    /// <summary>Gets the list of fines, retired ones last. Requires Fines.View.</summary>
    [Get("/fine-templates")]
    Task<IApiResponse<CollectionResponse<FineTemplateResponse>>> ListFineTemplatesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Adds an entry to the list of fines. Requires FineTemplates.Create.</summary>
    [Post("/fine-templates")]
    Task<IApiResponse<CreatedFineTemplateResponse>> CreateFineTemplateAsync(
        [Body] CreateFineTemplateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Changes, retires or brings back an entry. Requires FineTemplates.Edit.</summary>
    [Put("/fine-templates/{fineTemplateId}")]
    Task<IApiResponse> UpdateFineTemplateAsync(
        string fineTemplateId,
        [Body] UpdateFineTemplateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a fine never given. Requires FineTemplates.Delete.</summary>
    [Delete("/fine-templates/{fineTemplateId}")]
    Task<IApiResponse> DeleteFineTemplateAsync(string fineTemplateId, CancellationToken cancellationToken = default);

    /// <summary>Gets the fines given or paid at a tournament. Requires Fines.View.</summary>
    [Get("/tournaments/{tournamentId}/fines")]
    Task<IApiResponse<CollectionResponse<BowlerFineResponse>>> ListTournamentFinesAsync(
        string tournamentId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the unpaid fines of the bowlers registered at a tournament. Requires Fines.View.</summary>
    [Get("/tournaments/{tournamentId}/outstanding-fines")]
    Task<IApiResponse<CollectionResponse<BowlerFineResponse>>> ListOutstandingFinesAsync(
        string tournamentId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the living bowlers registered at a tournament. Requires Fines.Give.</summary>
    [Get("/tournaments/{tournamentId}/registered-bowlers")]
    Task<IApiResponse<CollectionResponse<RegisteredBowlerResponse>>> ListRegisteredBowlersAsync(
        string tournamentId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a year's fines and every unpaid one. Requires Fines.View.</summary>
    [Get("/fines")]
    Task<IApiResponse<PaginationResponse<BowlerFineResponse>>> ListFinesAsync(
        int year,
        string? status = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Counts the unpaid fines. Requires Fines.View.</summary>
    [Get("/fines/counts")]
    Task<IApiResponse<FineCountsResponse>> GetFineCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gives a registered or walk-in bowler a fine. Requires Fines.Give.</summary>
    [Post("/tournaments/{tournamentId}/fines")]
    Task<IApiResponse<GivenFineResponse>> GiveFineAsync(
        string tournamentId,
        [Body] GiveFineRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Changes an unpaid fine. Requires Fines.Edit.</summary>
    [Put("/fines/{fineId}")]
    Task<IApiResponse> EditFineAsync(
        string fineId,
        [Body] EditFineRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes an unpaid fine. Requires Fines.Delete.</summary>
    [Delete("/fines/{fineId}")]
    Task<IApiResponse> DeleteFineAsync(
        string fineId,
        uint version,
        CancellationToken cancellationToken = default);

    /// <summary>Waives an unpaid fine. Requires Fines.Waive.</summary>
    [Put("/fines/{fineId}/waiver")]
    Task<IApiResponse> WaiveFineAsync(
        string fineId,
        [Body] WaiveFineRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Marks an unpaid fine paid. Requires Fines.RecordPayment.</summary>
    [Put("/fines/{fineId}/payment")]
    Task<IApiResponse> RecordFinePaymentAsync(
        string fineId,
        [Body] RecordFinePaymentRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Puts a paid fine back to unpaid. Requires Fines.RecordPayment.</summary>
    [Delete("/fines/{fineId}/payment")]
    Task<IApiResponse> UndoFinePaymentAsync(
        string fineId,
        uint version,
        CancellationToken cancellationToken = default);
}
