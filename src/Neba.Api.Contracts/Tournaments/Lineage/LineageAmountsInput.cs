namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>The amounts staff set. A null clears the value.</summary>
public sealed record LineageAmountsInput
{
    /// <summary>The price of one game for one bowler.</summary>
    /// <example>3.50</example>
    public decimal? LineageRate { get; init; }

    /// <summary>The trophy donation.</summary>
    /// <example>50</example>
    public decimal? TrophyDonation { get; init; }

    /// <summary>The finals games, where the website cannot work them out.</summary>
    /// <example>48</example>
    public int? TypedFinalsGames { get; init; }
}