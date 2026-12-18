using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed class MarkTaxPayCompleteEndpoint(
    Messaging.ICommandHandler<MarkTaxPayCompleteCommand, CompletedTaxPayDto> commandHandler)
    : Endpoint<MarkTaxPayCompleteRequest, MarkTaxPayCompleteResponse>
{
    public override void Configure()
    {
        Put("{year}/pay/completion");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EnterTaxPay.PolicyName);
        PreProcessor<NoStorePreProcessor<MarkTaxPayCompleteRequest>>();

        Description(description => description
            .WithName("MarkTaxPayComplete")
            .WithTags("Admin")
            .Produces<MarkTaxPayCompleteResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(MarkTaxPayCompleteRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new MarkTaxPayCompleteCommand
        {
            Year = req.Year,
            AcknowledgeWarnings = req.Completion.AcknowledgeWarnings,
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
        await Send.OkAsync(new MarkTaxPayCompleteResponse
        {
            CompletedByName = result.Value.CompletedByName,
            CompletedAtUtc = result.Value.CompletedAtUtc
        }, ct);
    }
}
