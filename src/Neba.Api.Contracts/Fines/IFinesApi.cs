using Refit;

using Neba.Api.Contracts.Fines.CreateFineTemplate;
using Neba.Api.Contracts.Fines.ListFineTemplates;
using Neba.Api.Contracts.Fines.UpdateFineTemplate;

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
}
