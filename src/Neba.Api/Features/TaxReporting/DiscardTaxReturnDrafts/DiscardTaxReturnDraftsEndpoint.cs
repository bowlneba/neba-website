using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;

internal sealed class DiscardTaxReturnDraftsEndpoint(
    Messaging.ICommandHandler<DiscardTaxReturnDraftsCommand, Deleted> commandHandler)
    : Endpoint<DiscardTaxReturnDraftsRequest>
{
    public override void Configure()
    {
        Delete("{year}/forms/{form}/drafts");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<DiscardTaxReturnDraftsRequest>>();

        Description(description => description
            .WithName("DiscardTaxReturnDrafts")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DiscardTaxReturnDraftsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new DiscardTaxReturnDraftsCommand(
            TaxForm.FromName(req.Form), req.Year, new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
