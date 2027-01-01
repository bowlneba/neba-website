using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.Api.Features.Tournaments.GetTournament;

internal sealed class GetTournamentSummary : Summary<GetTournamentEndpoint>
{
    public GetTournamentSummary()
    {
        Summary = "Gets tournament details.";
        Description = "Retrieves full details for a tournament including schedule, entry info, bowling center, sponsors, oil patterns, and results (if available). Includes the Series the tournament is a Stage of, when it is one.";

        Response(200, "The tournament detail.",
            contentType: MediaTypeNames.Application.Json,
            example: new TournamentDetailResponse
            {
                SidePrizeFunds =
                [
                    new TournamentSidePrizeFundResponse
                    {
                        Name = "Youth Prize Fund",
                        MaximumAge = 17,
                        Total = 600m,
                        Sources = [new TournamentSidePrizeFundSourceResponse { Name = "NEBA", Amount = 600m }],
                        Places = [new SidePrizeFundPlaceResponse { Place = 1, Amount = 600m }],
                        Winners = []
                    }
                ],
                Id = "01JSTX1234567890ABCDEFGH1J",
                Name = "Spring Open",
                Season = "2024-2025 Season",
                StartDate = new DateOnly(2025, 3, 15),
                EndDate = new DateOnly(2025, 3, 15),
                StatsEligible = true,
                Status = "Completed",
                TitleEligible = true,
                TournamentType = "Singles",
                EntryFee = 75.00m,
                RegistrationUrl = null,
                AddedMoney = 500m,
                Reservations = 24,
                EntryCount = 48,
                PatternLengthCategory = "Medium",
                PatternRatioCategory = "Medium",
                HasOilPattern = true,
                LogoUrl = null,
                BowlingCenter = new TournamentDetailBowlingCenterResponse
                {
                    Name = "Acme Lanes",
                    City = "Springfield",
                    State = "MA",
                },
                Sponsors = [],
                OilPatterns =
                [
                    new TournamentDetailOilPatternResponse
                    {
                        OilPatternId = "01ARZ3NDEKTSV4RRFFQ69G5FAV",
                        Name = "Kegel Broadway",
                        Length = 40,
                        Volume = 22.5m,
                        LeftRatio = 4.0m,
                        RightRatio = 6.0m,
                        Rounds = ["Qualifying", "Finals"],
                    },
                ],
                Winners = ["Jane Smith"],
                Results =
                [
                    new TournamentResultResponse
                    {
                        BowlerName = "Jane Smith",
                        Place = 1,
                        PrizeMoney = 500m,
                        Points = 10,
                        SideCutName = null,
                        SideCutIndicator = null,
                    },
                    new TournamentResultResponse
                    {
                        BowlerName = "John Doe",
                        Place = 2,
                        PrizeMoney = 250m,
                        Points = 5,
                        SideCutName = "Senior",
                        SideCutIndicator = "#0000FF",
                    },
                ],
            });

        Response(404, "Tournament not found.");
    }
}