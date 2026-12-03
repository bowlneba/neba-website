using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed class SaveBowlerAddressEndpoint(Messaging.ICommandHandler<SaveBowlerAddressCommand, Updated> commandHandler)
    : Endpoint<SaveBowlerAddressRequest>
{
    public override void Configure()
    {
        Put("{bowlerId}/address");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveBowlerAddressRequest>>();

        Description(description => description
            .WithName("SaveBowlerAddress")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SaveBowlerAddressRequest req, CancellationToken ct)
    {
        var input = req.Address;

        var result = await commandHandler.HandleAsync(
            new SaveBowlerAddressCommand
            {
                BowlerId = new BowlerId(req.BowlerId),
                Version = input.Version,
                Unit = input.Unit,
                CannotBeVerified = input.CannotBeVerified,
                MatchToken = input.Typed is null ? input.MatchToken : null,
                Typed = input.Typed is null
                    ? null
                    : new TypedBowlerAddress
                    {
                        Street = input.Typed.Street,
                        City = input.Typed.City,
                        Region = input.Typed.Region,
                        Country = Country.FromValue(input.Typed.Country),
                        PostalCode = input.Typed.PostalCode
                    }
            }, ct);

        if (result.IsError)
        {
            await BowlerAddressResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
