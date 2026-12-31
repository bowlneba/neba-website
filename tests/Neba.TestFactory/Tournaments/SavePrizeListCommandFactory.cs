using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SavePrizeList;

namespace Neba.TestFactory.Tournaments;

public static class SavePrizeListCommandFactory
{
    internal static SavePrizeListCommand Create(
        TournamentId? tournamentId = null,
        IReadOnlyCollection<SidePrizeDefinition>? sidePrizes = null,
        decimal? highSideCutTotal = null,
        IReadOnlyCollection<PlaceScholarshipMark>? placeMarks = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentId.New(),
            SidePrizes = sidePrizes ?? [SidePrizeDefinitionFactory.Create()],
            HighSideCutTotal = highSideCutTotal,
            PlaceMarks = placeMarks ?? []
        };
}
