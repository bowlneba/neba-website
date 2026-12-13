using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed class ChangeLegalNameEndpoint(Messaging.ICommandHandler<ChangeLegalNameCommand, Updated> commandHandler)
    : Endpoint<ChangeLegalNameRequest>
{
    public override void Configure()
    {
        Put("{bowlerId}/legal-name");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyTin.MfaPolicyName);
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
