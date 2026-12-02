using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Series.GetSeriesAdvancement;

namespace Neba.Api.Features.Series.GetSeriesAdvancement;

internal sealed class GetSeriesAdvancementSummary : Summary<GetSeriesAdvancementEndpoint>
{
    public GetSeriesAdvancementSummary()
    {
        Summary = "Gets a Series' advancement.";
        Description = "Returns each tournament's status, output and markers (including whether a person can mark it Official), the Bowler of the Year point list (its tournament, date, status, vacancies, bowlers and picks), the target field size, the positions with their prize and paid amounts, the Finale's state and the Version that writes must send. Kind, status and tournament status are names. Requires the Series.EditSeries, Series.MakeStageOfficial or Series.ManageFinale permission.";

        Response(200, "The Series' advancement.",
            contentType: MediaTypeNames.Application.Json,
            example: new SeriesAdvancementResponse
            {
                Version = 4,
                PointsList = new PointsListResponse
                {
                    TournamentId = "01JSTX1234567890ABCDEFGHIM",
                    TournamentName = "Westgate Lanes",
                    TournamentEndDate = new DateOnly(2025, 6, 28),
                    IsChosenTournament = false,
                    Status = "Computed",
                    IsStale = false,
                    AsOf = new DateOnly(2025, 6, 28),
                    VacancyCount = 1,
                    ComputedAt = new DateTimeOffset(2025, 6, 29, 15, 0, 0, TimeSpan.Zero),
                    CanMakeOfficial = false,
                    Entries = [new PointsListEntryResponse { BowlerId = "01JSTX1234567890ABCDEFGHIP", BowlerName = "Pat Jones", Points = 412 }],
                    Overrides = [],
                },
                TargetField = 8,
                Stages =
                [
                    new StageAdvancementResponse
                    {
                        StageId = "01JSTX1234567890ABCDEFGHIL",
                        Order = 1,
                        Kind = "Qualifying",
                        Status = "Computed",
                        IsStale = false,
                        NeedsSquad = false,
                        ComputedAt = new DateTimeOffset(2025, 6, 1, 15, 0, 0, TimeSpan.Zero),
                        CanMakeOfficial = true,
                        SlotCount = 8,
                        VacantSlotCount = 0,
                        TournamentId = "01JSTX1234567890ABCDEFGHIM",
                        TournamentStatus = "Completed",
                        Entries =
                        [
                            new FieldEntryResponse
                            {
                                BowlerId = "01JSTX1234567890ABCDEFGHIN",
                                BowlerName = "Dave Smith",
                                SourceStageId = "01JSTX1234567890ABCDEFGHIL",
                                Place = 1,
                                ViaOverride = false,
                            },
                        ],
                        AlreadyAdvanced = [],
                        Overrides = [],
                        SurvivorOutcomes = [],
                    },
                ],
                Positions =
                [
                    new SeriesPositionResponse
                    {
                        BowlerId = "01JSTX1234567890ABCDEFGHIN",
                        BowlerName = "Dave Smith",
                        Position = 5,
                        Bowled = true,
                        IsFinalist = false,
                        TournamentPlace = 3,
                        ComputedPosition = 5,
                        SettledBy = "Placement",
                        PrizeAmount = 200m,
                        PaidAmount = 175m,
                        CanBeChosen = true,
                    },
                ],
                Finale = new AdvancementFinaleResponse
                {
                    FinalistCount = 4,
                    CanReplace = true,
                    CanEnterOrder = true,
                    CanMarkOfficial = false,
                },
            });

        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.EditSeries, Series.MakeStageOfficial and Series.ManageFinale.");
        Response(404, "Series not found.");
    }
}