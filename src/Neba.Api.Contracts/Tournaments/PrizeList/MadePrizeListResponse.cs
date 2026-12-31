namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>The two copies just made.</summary>
public sealed record MadePrizeListResponse
{
    /// <summary>The public list.</summary>
    public required SavedPrizeListCopyResponse Public { get; init; }

    /// <summary>The USBC copy.</summary>
    public required SavedPrizeListCopyResponse Usbc { get; init; }
}
