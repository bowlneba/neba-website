namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>The amounts staff set. A null clears the value.</summary>
public sealed record LineageAmountsInput
{
    /// <summary>The price of one game for one bowler.</summary>
    public decimal? LineageRate { get; init; }

    /// <summary>The trophy donation.</summary>
    public decimal? TrophyDonation { get; init; }

    /// <summary>The finals games, where the website cannot work them out.</summary>
    public int? TypedFinalsGames { get; init; }
}
