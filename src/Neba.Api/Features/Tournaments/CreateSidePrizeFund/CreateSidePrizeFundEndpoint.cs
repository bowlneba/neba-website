using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.CreateSidePrizeFund;

internal sealed class CreateSidePrizeFundEndpoint(Messaging.ICommandHandler<CreateSidePrizeFundCommand, SidePrizeFundId> commandHandler)
    : Endpoint<CreateSidePrizeFundRequest, CreatedSidePrizeFundResponse>
{
    public override void Configure()
    {
        Post("{tournamentId}/side-prize-funds");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageSideFunds.PolicyName);
        PreProcessor<NoStorePreProcessor<CreateSidePrizeFundRequest>>();

        Description(description => description
            .WithName("CreateSidePrizeFund")
            .WithTags("Admin")
            .Produces<CreatedSidePrizeFundResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(CreateSidePrizeFundRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new CreateSidePrizeFundCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                Fund = req.Fund.ToDefinition()
            },
            ct);

        if (result.IsError)
        {
            await SidePrizeFundResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.CreatedAtAsync(
            "ListSidePrizeFunds",
            routeValues: new { tournamentId = req.TournamentId },
            responseBody: new CreatedSidePrizeFundResponse { Id = result.Value.Value.ToString() },
            cancellation: ct);
    }
}
