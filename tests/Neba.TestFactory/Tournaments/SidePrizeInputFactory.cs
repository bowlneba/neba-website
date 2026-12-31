using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeInputFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGH1J";
    public const decimal ValidAmount = 75m;

    public static SidePrizeInput Create(
        int? kind = null,
        int? ballReason = null,
        string? bowlerId = null,
        decimal? amount = null,
        bool isScholarship = false)
    {
        var chosen = kind ?? SidePrizeKindValues.HighQualifier;

        return new()
        {
            Kind = chosen,
            BallReason = ballReason ?? (chosen == SidePrizeKindValues.Ball ? BallPrizeReasonValues.FirstOut : null),
            BowlerId = bowlerId ?? ValidBowlerId,
            Amount = amount ?? (chosen is SidePrizeKindValues.Ball or SidePrizeKindValues.HighSideCut ? null : ValidAmount),
            IsScholarship = isScholarship
        };
    }
}
