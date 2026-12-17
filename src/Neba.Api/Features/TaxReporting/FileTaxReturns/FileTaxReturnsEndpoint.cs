using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

internal sealed class FileTaxReturnsEndpoint(Messaging.ICommandHandler<FileTaxReturnsCommand, QueuedFilingDto> commandHandler)
    : Endpoint<FileTaxReturnsRequest, FileTaxReturnsResponse>
{
    public override void Configure()
    {
        Post("{year}/forms/{form}/transmissions");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<FileTaxReturnsRequest>>();

        Description(description => description
            .WithName("FileTaxReturns")
            .WithTags("Admin")
            .Produces<FileTaxReturnsResponse>(StatusCodes.Status202Accepted)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(FileTaxReturnsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new FileTaxReturnsCommand(
            TaxForm.FromName(req.Form),
            req.Year,
            req.Transmission.ExpectedCount,
            new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.ResponseAsync(
            new FileTaxReturnsResponse { FilingId = result.Value.FilingId.Value.ToString() },
            StatusCodes.Status202Accepted, ct);
    }
}