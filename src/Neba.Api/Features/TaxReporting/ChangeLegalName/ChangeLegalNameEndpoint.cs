using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Microsoft.AspNetCore.Authorization;

using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;
using Neba.Api.Security.Infrastructure.Authorization;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed class ChangeLegalNameEndpoint(Messaging.ICommandHandler<ChangeLegalNameCommand, Updated> commandHandler,
    IAuthorizationService authorization)
    : Endpoint<ChangeLegalNameRequest>
{
    public override void Configure()
    {
        Put("{bowlerId}/legal-name");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        // A recent code is needed only for a verified bowler, which the handler knows.
        Policies(PermissionCatalog.VerifyTin.PolicyName);
        PreProcessor<NoStorePreProcessor<ChangeLegalNameRequest>>();

        Description(description => description
            .WithName("ChangeLegalName")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(ChangeLegalNameRequest req, CancellationToken ct)
    {
        var input = req.LegalName;

        var result = await commandHandler.HandleAsync(new ChangeLegalNameCommand
        {
            BowlerId = new BowlerId(req.BowlerId),
            FirstName = input.FirstName,
            MiddleName = input.MiddleName,
            LastName = input.LastName,
            Suffix = string.IsNullOrWhiteSpace(input.Suffix) ? null : NameSuffix.FromValue(input.Suffix),
            Nickname = input.Nickname,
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