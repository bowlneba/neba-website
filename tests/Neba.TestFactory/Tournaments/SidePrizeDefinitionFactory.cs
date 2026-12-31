using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeDefinitionFactory
{
    public const decimal ValidAmount = 75m;

    internal static SidePrizeDefinition Create(
        SidePrizeKind? kind = null,
        BallPrizeReason? ballReason = null,
        BowlerId? bowlerId = null,
        decimal? amount = null,
        bool isScholarship = false)
    {
        var chosen = kind ?? SidePrizeKind.HighQualifier;

        return new(
            chosen,
            ballReason ?? (chosen == SidePrizeKind.Ball ? BallPrizeReason.FirstOut : null),
            bowlerId ?? BowlerId.New(),
            amount ?? (chosen == SidePrizeKind.Ball || chosen == SidePrizeKind.HighSideCut ? null : ValidAmount),
            isScholarship);
    }

    internal static SidePrizeDefinition Ball(BowlerId bowlerId, BallPrizeReason? reason = null)
        => Create(SidePrizeKind.Ball, reason, bowlerId);

    internal static SidePrizeDefinition HighSideCut(BowlerId bowlerId, bool isScholarship = false)
        => Create(SidePrizeKind.HighSideCut, bowlerId: bowlerId, isScholarship: isScholarship);
}
