using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.CheckAllUnverifiedTins;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

internal sealed class CheckAllUnverifiedTinsEndpoint(Messaging.ICommandHandler<CheckAllUnverifiedTinsCommand, int> commandHandler)
    : Endpoint<CheckAllUnverifiedTinsRequest, CheckAllUnverifiedTinsResponse>
{
    public override void Configure()
    {
        Post("{year}/tin-checks");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyTin.PolicyName);
        PreProcessor<NoStorePreProcessor<CheckAllUnverifiedTinsRequest>>();

        Description(description =>
        {
            // The request has no body, so it must not need a content type.
            description.ClearDefaultAccepts();
            description
                .WithName("CheckAllUnverifiedTins")
                .WithTags("Admin")
                .Produces<CheckAllUnverifiedTinsResponse>(StatusCodes.Status202Accepted)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden);
        });
    }

    public override async Task HandleAsync(CheckAllUnverifiedTinsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new CheckAllUnverifiedTinsCommand { Year = req.Year }, ct);

        if (result.IsError)
        {
            AddError(result.FirstError.Description, result.FirstError.Code);
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        // Stryker disable once Statement
        await Send.ResponseAsync(
            new CheckAllUnverifiedTinsResponse { QueuedCount = result.Value }, StatusCodes.Status202Accepted, ct);
    }
}