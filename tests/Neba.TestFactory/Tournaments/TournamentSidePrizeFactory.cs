using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFactory
{
    public static TournamentSidePrize Create(
        SidePrizeKind? kind = null,
        BowlerId? bowlerId = null,
        decimal? amount = null,
        bool isScholarship = false,
        bool teamEvent = false)
    {
        var result = TournamentSidePrize.Create(
            SidePrizeDefinitionFactory.Create(
                kind, bowlerId: bowlerId, amount: amount ?? (kind == SidePrizeKind.HighSideCut ? 50m : null),
                isScholarship: isScholarship),
            teamEvent);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create side prize: {result.Errors[0].Description}")
            : result.Value;
    }
}
