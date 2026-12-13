using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.VerifyTinManually;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.VerifyTinManually;

internal sealed class VerifyTinManuallyEndpoint(Messaging.ICommandHandler<VerifyTinManuallyCommand, Updated> commandHandler)
    : Endpoint<VerifyTinManuallyRequest>
{
    public override void Configure()
    {
        Put("{bowlerId}/manual-verification");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyTin.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<VerifyTinManuallyRequest>>();

        Description(description => description
            .WithName("VerifyTinManually")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(VerifyTinManuallyRequest req, CancellationToken ct)
    {
        var input = req.Verification;

        var result = await commandHandler.HandleAsync(new VerifyTinManuallyCommand
        {
            BowlerId = new BowlerId(req.BowlerId),
            Reason = input.Reason,
            Version = input.Version,
            PerformedByName = User.CallerDisplayName
        }, ct);

        if (result.IsError)
        {
            await TinMatchingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
