using Ardalis.SmartEnum;

using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Why a ball was given.</summary>
public sealed class BallPrizeReason : SmartEnum<BallPrizeReason>
{
    /// <summary>First out of the money.</summary>
    public static readonly BallPrizeReason FirstOut = new(BallPrizeReasonNames.FirstOut, BallPrizeReasonValues.FirstOut);

    /// <summary>Raffle.</summary>
    public static readonly BallPrizeReason Raffle = new(BallPrizeReasonNames.Raffle, BallPrizeReasonValues.Raffle);

    /// <summary>Any other reason.</summary>
    public static readonly BallPrizeReason Other = new(BallPrizeReasonNames.Other, BallPrizeReasonValues.Other);

    private BallPrizeReason(string name, int value) : base(name, value) { }
}
