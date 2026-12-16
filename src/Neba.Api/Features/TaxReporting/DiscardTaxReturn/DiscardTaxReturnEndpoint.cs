using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturn;

internal sealed class DiscardTaxReturnEndpoint(Messaging.ICommandHandler<DiscardTaxReturnCommand, Deleted> commandHandler)
    : Endpoint<DiscardTaxReturnRequest>
{
    public override void Configure()
    {
        Delete("{id}");
        Group<TaxReturnsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReturns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<DiscardTaxReturnRequest>>();

        Description(description => description
            .WithName("DiscardTaxReturn")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DiscardTaxReturnRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new DiscardTaxReturnCommand(
            new TaxReturnId(req.Id), new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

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
