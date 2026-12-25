using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.ListOutstandingFines;

internal sealed class ListOutstandingFinesEndpoint(Messaging.IQueryHandler<ListOutstandingFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>> queryHandler)
    : Endpoint<ListOutstandingFinesRequest, CollectionResponse<BowlerFineResponse>>
{
    public override void Configure()
    {
        Get("{tournamentId}/outstanding-fines");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewFines.PolicyName);
        PreProcessor<NoStorePreProcessor<ListOutstandingFinesRequest>>();

        Description(description => description
            .WithName("ListOutstandingFines")
            .WithTags("Admin")
            .Produces<CollectionResponse<BowlerFineResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(ListOutstandingFinesRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(new ListOutstandingFinesQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            await FineResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<BowlerFineResponse> { Items = [.. result.Value.Select(fine => fine.ToResponse())] },
            ct);
    }
}