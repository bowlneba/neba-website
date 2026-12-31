using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeResponseFactory
{
    public const string ValidBowlerId = PrizeBowlerResponseFactory.ValidBowlerId;

    public static SidePrizeResponse Create(
        string kind = SidePrizeKindNames.HighQualifier,
        string? ballReason = null,
        string? bowlerId = null,
        decimal? amount = null,
        bool isScholarship = false)
        => new()
        {
            Kind = kind,
            BallReason = ballReason ?? (kind == SidePrizeKindNames.Ball ? BallPrizeReasonNames.FirstOut : null),
            BowlerId = bowlerId ?? ValidBowlerId,
            Amount = amount ?? (kind == SidePrizeKindNames.Ball ? null : 75m),
            IsScholarship = isScholarship
        };
}
