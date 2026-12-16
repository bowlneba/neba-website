using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Microsoft.AspNetCore.Authorization;

using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;
using Neba.Api.Security.Infrastructure.Authorization;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.ReturnToSoftware;

internal sealed class ReturnToSoftwareEndpoint(Messaging.ICommandHandler<ReturnToSoftwareCommand, Updated> commandHandler,
    IAuthorizationService authorization)
    : Endpoint<ReturnToSoftwareRequest>
{
    public override void Configure()
    {
        Put("{bowlerId}/name-owner");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        // A recent code is needed only for a verified bowler, which the handler knows.
        Policies(PermissionCatalog.VerifyTin.PolicyName);
        PreProcessor<NoStorePreProcessor<ReturnToSoftwareRequest>>();

        Description(description => description
            .WithName("ReturnToSoftware")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(ReturnToSoftwareRequest req, CancellationToken ct)
    {
        var input = req.NameOwner;

        var result = await commandHandler.HandleAsync(new ReturnToSoftwareCommand
        {
            BowlerId = new BowlerId(req.BowlerId),
            Reason = input.Reason,
            Version = input.Version,
            PerformedByName = User.CallerDisplayName,
            HasRecentCode = (await authorization.AuthorizeAsync(User, PermissionCatalog.VerifyTin.MfaPolicyName)).Succeeded
        }, ct);

        if (result.IsError)
        {
            if (result.FirstError == TinProfileErrors.RecentCodeRequired)
            {
                await Send.ResultAsync(RecentTwoFactorCodeAuthorizationResultHandler.RecentCodeRequired());
                // Stryker disable once Statement
                return;
            }

            await TinMatchingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}