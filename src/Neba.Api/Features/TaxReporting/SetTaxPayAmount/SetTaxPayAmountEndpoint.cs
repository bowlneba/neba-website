using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed class SetTaxPayAmountEndpoint(
    Messaging.ICommandHandler<SetTaxPayAmountCommand, SavedTaxPayAmountDto> commandHandler)
    : Endpoint<SetTaxPayAmountRequest, SetTaxPayAmountResponse>
{
    public override void Configure()
    {
        Put("{year}/pay/amounts/{bowlerId}");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        // No recent code: the amount sends nothing.
        Policies(PermissionCatalog.EnterTaxPay.PolicyName);
        PreProcessor<NoStorePreProcessor<SetTaxPayAmountRequest>>();

        Description(description => description
            .WithName("SetTaxPayAmount")
            .WithTags("Admin")
            .Produces<SetTaxPayAmountResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SetTaxPayAmountRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new SetTaxPayAmountCommand
        {
            Year = req.Year,
            BowlerId = new BowlerId(req.BowlerId),
            Amount = req.Pay.Amount,
            ExpectedVersion = req.Pay.ExpectedVersion,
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
        await Send.OkAsync(new SetTaxPayAmountResponse
        {
            Amount = result.Value.Amount,
            EntryCountWhenSet = result.Value.EntryCountWhenSet,
            EnteredByName = result.Value.EnteredByName,
            EnteredAtUtc = result.Value.EnteredAtUtc,
            Version = result.Value.Version,
            YearReopened = result.Value.YearReopened
        }, ct);
    }
}
