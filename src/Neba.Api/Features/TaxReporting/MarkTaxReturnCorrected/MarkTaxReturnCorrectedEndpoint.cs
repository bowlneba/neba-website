using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;

internal sealed class MarkTaxReturnCorrectedEndpoint(Messaging.ICommandHandler<MarkTaxReturnCorrectedCommand, Updated> commandHandler)
    : Endpoint<MarkTaxReturnCorrectedRequest>
{
    public override void Configure()
    {
        Put("{id}/correction");
        Group<TaxReturnsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReturns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<MarkTaxReturnCorrectedRequest>>();

        Description(description =>
        {
            description.ClearDefaultAccepts();
            description
                .WithName("MarkTaxReturnCorrected")
                .WithTags("Admin")
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(MarkTaxReturnCorrectedRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new MarkTaxReturnCorrectedCommand(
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