using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Series.ListSeries;

namespace Neba.Api.Features.Series.ListSeries;

internal sealed class ListSeriesSummary : Summary<ListSeriesEndpoint>
{
    public ListSeriesSummary()
    {
        Summary = "Lists every Series, newest season first.";
        Description = "Lists every Series, newest season first, each with its next tournament (the first whose tournament hasn't ended).";

        Response(200, "The Series.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<SeriesSummaryResponse>
            {
                Items =
                [
                    new SeriesSummaryResponse
                    {
                        Id = "01JSTX1234567890ABCDEFGH1J",
                        Name = "2025 Vincent Hall Memorial Series",
                        SeasonId = "01JSTX1234567890ABCDEFGH1K",
                        SeasonDescription = "2025 Season",
                        SeasonStartDate = new DateOnly(2025, 1, 1),
                        SeasonEndDate = new DateOnly(2025, 12, 31),
                        QualifyingStageCount = 8,
                        SurvivorStageCount = 2,
                        PlacementStageCount = 1,
                        StageTournamentIds = ["01JSTX1234567890ABCDEFGH11"],
                        NextStage = new SeriesNextStageResponse
                        {
                            Kind = "Qualifying",
                            TournamentId = "01JSTX1234567890ABCDEFGH11",
                            TournamentName = "Westgate Lanes",
                            TournamentStartDate = new DateOnly(2025, 5, 31),
                            TournamentEndDate = new DateOnly(2025, 5, 31),
                        },
                    },
                    new SeriesSummaryResponse
                    {
                        Id = "01JSTX1234567890ABCDEFGH1M",
                        Name = "2024 Vincent Hall Memorial Series",
                        SeasonId = "01JSTX1234567890ABCDEFGH1N",
                        SeasonDescription = "2024 Season",
                        SeasonStartDate = new DateOnly(2024, 1, 1),
                        SeasonEndDate = new DateOnly(2024, 12, 31),
                        QualifyingStageCount = 8,
                        SurvivorStageCount = 2,
                        PlacementStageCount = 1,
                        StageTournamentIds = ["01JSTX1234567890ABCDEFGH1P"],
                        ChampionName = "Jane Doe",
                    },
                ],
            });
    }
}