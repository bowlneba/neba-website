using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.ListRegistrations;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed class ListRegistrationsEndpoint(
    IQueryHandler<ListRegistrationsQuery, ErrorOr<SquadRegistrationsDto>> queryHandler)
    : Endpoint<ListRegistrationsRequest, SquadRegistrationsResponse>
{
    public override void Configure()
    {
        Get("{id}/squads/{squadId}/registrations");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewRegistrations.PolicyName);
        PreProcessor<NoStorePreProcessor<ListRegistrationsRequest>>();

        Description(description => description
            .WithName("ListRegistrations")
            .WithTags("Admin")
            .Produces<SquadRegistrationsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListRegistrationsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListRegistrationsQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                SquadId = new SquadId(req.SquadId)
            },
            ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.NotFound
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status500InternalServerError,
                ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new SquadRegistrationsResponse
            {
                Registrations = [.. result.Value.Registrations.Select(registration => new RegistrationResponse
                {
                    RegistrationId = registration.Id.Value.ToString(),
                    BowlerId = registration.BowlerId.Value.ToString(),
                    BowlerName = registration.BowlerName,
                    Status = registration.Status,
                    LaneNumber = registration.LaneNumber,
                    SpotLetter = registration.SpotLetter,
                    BoughtMembership = registration.BoughtMembership,
                    IsReentry = registration.IsReentry,
                    HallOfFame = registration.HallOfFame,
                    SideCutId = registration.SideCutId?.Value.ToString(),
                    SideCutUnknown = registration.SideCutUnknown
                })],
                LanePairs = [.. result.Value.LanePairs.Select(pair => new LanePairResponse
                {
                    FirstLane = pair.FirstLane,
                    MaxBowlers = pair.MaxBowlers
                })],
                AllPairsKnown = result.Value.AllPairsKnown,
                SideCuts = [.. result.Value.SideCuts.Select(sideCut => new SquadSideCutResponse
                {
                    SideCutId = sideCut.SideCutId.Value.ToString(),
                    Name = sideCut.Name,
                    Color = sideCut.Color,
                    Priority = sideCut.Priority,
                    Ratio = sideCut.Ratio,
                    DisplayOrder = sideCut.DisplayOrder
                })]
            },
            ct);
    }
}