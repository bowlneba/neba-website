using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

internal sealed class RemoveTaxPayAmountEndpoint(
    Messaging.ICommandHandler<RemoveTaxPayAmountCommand, Deleted> commandHandler)
    : Endpoint<RemoveTaxPayAmountRequest>
{
    public override void Configure()
    {
        Delete("{year}/pay/amounts/{bowlerId}");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EnterTaxPay.PolicyName);
        PreProcessor<NoStorePreProcessor<RemoveTaxPayAmountRequest>>();

        Description(description => description
            .WithName("RemoveTaxPayAmount")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(RemoveTaxPayAmountRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new RemoveTaxPayAmountCommand
        {
            Year = req.Year,
            BowlerId = new BowlerId(req.BowlerId),
            // The validator requires it.
            Version = req.Version.GetValueOrDefault(),
            Caller = new FilingCaller(User.CallerUserId, User.CallerDisplayName)
        }, ct);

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
