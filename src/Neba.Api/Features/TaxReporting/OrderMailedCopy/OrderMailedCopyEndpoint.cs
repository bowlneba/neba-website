using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.OrderMailedCopy;

internal sealed class OrderMailedCopyEndpoint(Messaging.ICommandHandler<OrderMailedCopyCommand, MailOrderDto> commandHandler)
    : Endpoint<OrderMailedCopyRequest>
{
    public override void Configure()
    {
        Post("{id}/mailed-copy");
        Group<TaxReturnsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReturns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<OrderMailedCopyRequest>>();

        Description(description =>
        {
            description.ClearDefaultAccepts();
            description
                .WithName("OrderMailedCopy")
                .WithTags("Admin")
                .Produces(StatusCodes.Status202Accepted)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(OrderMailedCopyRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new OrderMailedCopyCommand(
            new TaxReturnId(req.Id), new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        if (result.Value.AlreadyOrdered)
        {
            await Send.NoContentAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.ResultAsync(Results.Accepted());
    }
}