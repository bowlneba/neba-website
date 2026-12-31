namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>Values sent on commands. The names match BallPrizeReason.</summary>
public static class BallPrizeReasonValues
{
    /// <summary>First out of the money.</summary>
    public const int FirstOut = 1;

    /// <summary>Raffle.</summary>
    public const int Raffle = 2;

    /// <summary>Any other reason.</summary>
    public const int Other = 3;
}
