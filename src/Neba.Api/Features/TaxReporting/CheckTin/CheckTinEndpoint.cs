using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.CheckTin;
using Neba.Api.Features.Bowlers.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed class CheckTinEndpoint(Messaging.ICommandHandler<CheckTinCommand, TinCheckDto> commandHandler)
    : Endpoint<CheckTinRequest, TinCheckResponse>
{
    public override void Configure()
    {
        Post("{bowlerId}/tin-checks");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyTin.PolicyName);
        PreProcessor<NoStorePreProcessor<CheckTinRequest>>();

        Description(description =>
        {
            // The request has no body, so it must not need a content type.
            description.ClearDefaultAccepts();
            description
                .WithName("CheckTin")
                .WithTags("Admin")
                .Produces<TinCheckResponse>(StatusCodes.Status200OK)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(CheckTinRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new CheckTinCommand { BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (result.IsError)
        {
            await TinMatchingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new TinCheckResponse
        {
            Status = dto.Status,
            TriesLeft = dto.TriesLeft,
            CanTryAgainAtUtc = dto.CanTryAgainAtUtc
        }, ct);
    }
}
