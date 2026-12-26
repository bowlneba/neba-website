using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.ListRegistrations;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed class ListRegistrationsSummary
    : Summary<ListRegistrationsEndpoint>
{
    public ListRegistrationsSummary()
    {
        Summary = "Lists a squad's registrations and lane pairs.";
        Description = "For staff. Returns every bowler in the squad, reserved or paid, with their lane if they have one, "
            + "and every pair of lanes with the most it holds. Still answers after the tournament ends.";

        ExampleRequest = new ListRegistrationsRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y"
        };

        Response<SquadRegistrationsResponse>(200, "The squad's registrations and lane pairs.",
            contentType: MediaTypeNames.Application.Json,
            example: new SquadRegistrationsResponse
            {
                Registrations =
                [
                    new RegistrationResponse
                    {
                        RegistrationId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Z",
                        BowlerId = "01JZ8K3M4N5P6Q7R8S9T0V1W30",
                        BowlerName = "Jane Smith",
                        Status = "Paid",
                        LaneNumber = 1,
                        SpotLetter = "A",
                        BoughtMembership = false,
                        IsReentry = false,
                        HallOfFame = false,
                        SideCutId = "01JZ8K3M4N5P6Q7R8S9T0V1W33",
                        SideCutUnknown = false
                    },
                    new RegistrationResponse
                    {
                        RegistrationId = "01JZ8K3M4N5P6Q7R8S9T0V1W31",
                        BowlerId = "01JZ8K3M4N5P6Q7R8S9T0V1W32",
                        BowlerName = "Sam Jones",
                        Status = "Reserved",
                        LaneNumber = null,
                        SpotLetter = null,
                        BoughtMembership = false,
                        IsReentry = false,
                        HallOfFame = false,
                        SideCutId = null,
                        SideCutUnknown = true
                    }
                ],
                LanePairs =
                [
                    new LanePairResponse { FirstLane = 1, MaxBowlers = 5 },
                    new LanePairResponse { FirstLane = 3, MaxBowlers = 5 }
                ],
                AllPairsKnown = true,
                SideCuts =
                [
                    new SquadSideCutResponse
                    {
                        SideCutId = "01JZ8K3M4N5P6Q7R8S9T0V1W33",
                        Name = "Senior",
                        Color = "#0000FF",
                        Priority = 1,
                        Ratio = 7,
                        DisplayOrder = 3
                    }
                ]
            });

        Response<ProblemDetails>(400, "An ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not view registrations.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament or squad was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}