using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Bowlers.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressEndpoint(Messaging.ICommandHandler<ResendBowlerAddressCommand, Success> commandHandler)
    : Endpoint<ResendBowlerAddressRequest>
{
    public override void Configure()
    {
        Post("{bowlerId}/address/software-sends");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<ResendBowlerAddressRequest>>();

        Description(description =>
        {
            // The request has no body, so it must not need a content type.
            description.ClearDefaultAccepts();
            description
                .WithName("ResendBowlerAddress")
                .WithTags("Admin")
                .Produces(StatusCodes.Status202Accepted)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(ResendBowlerAddressRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new ResendBowlerAddressCommand { BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (result.IsError)
        {
            await BowlerAddressResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.StatusCodeAsync(StatusCodes.Status202Accepted, ct);
    }
}
