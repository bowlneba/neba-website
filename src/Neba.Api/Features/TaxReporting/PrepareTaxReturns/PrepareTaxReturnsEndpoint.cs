using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed class PrepareTaxReturnsEndpoint(Messaging.ICommandHandler<PrepareTaxReturnsCommand, PreparedFilingDto> commandHandler)
    : Endpoint<PrepareTaxReturnsRequest, PrepareTaxReturnsResponse>
{
    public override void Configure()
    {
        Post("{year}/forms/{form}/returns");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<PrepareTaxReturnsRequest>>();

        Description(description => description
            .WithName("PrepareTaxReturns")
            .WithTags("Admin")
            .Produces<PrepareTaxReturnsResponse>(StatusCodes.Status202Accepted)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(PrepareTaxReturnsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new PrepareTaxReturnsCommand
        {
            Form = TaxForm.FromName(req.Form),
            TaxYear = req.Year,
            OverrideReasons = req.Preparation.OverrideReasons
                .ToDictionary(reason => new BowlerId(reason.BowlerId), reason => reason.Reason),
            Caller = new FilingCaller(User.CallerUserId, User.CallerDisplayName),
        }, ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.ResponseAsync(new PrepareTaxReturnsResponse
        {
            FilingId = result.Value.FilingId.Value.ToString(),
            ReturnCount = result.Value.ReturnCount,
        }, StatusCodes.Status202Accepted, ct);
    }
}
