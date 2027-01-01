using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Seasons.ListTournamentsInSeason;

namespace Neba.Api.Features.Tournaments.ListTournamentsInSeason;

internal sealed class ListTournamentsInSeasonSummary
    : Summary<ListTournamentsInSeasonEndpoint>
{
    public ListTournamentsInSeasonSummary()
    {
        Summary = "Lists all tournaments in a season.";
        Description = "Retrieves all tournaments for the given season, including dates, entry fees, bowling center, sponsors, and oil patterns. Includes the Series each tournament is a Stage of, when it is one.";

        Response(200, "The list of tournaments.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<SeasonTournamentResponse>
            {
                Items =
                [
                    new SeasonTournamentResponse
                    {
                        SidePrizeFunds = [new SeasonTournamentSidePrizeFundResponse { Name = "Youth Prize Fund", Total = 600m, SponsorNames = ["Acme Lanes"] }],
                        Id = "01JSTX1234567890ABCDEFGH1J",
                        Name = "Spring Open",
                        StartDate = new DateOnly(2025, 3, 15),
                        EndDate = new DateOnly(2025, 3, 15),
                        TournamentType = "Singles",
                        Status = "Completed",
                        TitleEligible = true,
                        StatsEligible = true,
                        EntryFee = 75.00m,
                        RegistrationUrl = null,
                        AddedMoney = 500m,
                        Reservations = 24,
                        PatternLengthCategory = "Medium",
                        PatternRatioCategory = "Medium",
                        LogoUrl = null,
                        Winners = ["Jane Smith"],
                        BowlingCenter = new TournamentBowlingCenterResponse
                        {
                            Name = "Acme Lanes",
                            City = "Springfield",
                            State = "MA",
                        },
                        Sponsors = [],
                        OilPatterns =
                        [
                            new TournamentOilPatternResponse
                            {
                                Name = "Kegel Broadway",
                                Length = 40,
                                Volume = 22.5m,
                                LeftRatio = 4.0m,
                                RightRatio = 6.0m,
                                Rounds = ["Qualifying", "Finals"],
                            },
                        ],
                    },
                ],
            });

        Response(400, "Invalid season ID.");
    }
}