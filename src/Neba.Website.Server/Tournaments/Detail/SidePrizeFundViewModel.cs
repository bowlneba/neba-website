namespace Neba.Website.Server.Tournaments.Detail;

/// <summary>A side prize fund as the tournament page shows it.</summary>
public sealed record SidePrizeFundViewModel
{
    /// <summary>The fund's name.</summary>
    public required string Name { get; init; }

    /// <summary>Who can win it, as a sentence.</summary>
    public required string Sentence { get; init; }

    /// <summary>All the money in the fund.</summary>
    public required decimal Total { get; init; }

    /// <summary>Where the money came from.</summary>
    public required IReadOnlyList<SidePrizeFundSourceViewModel> Sources { get; init; }

    /// <summary>What each place pays, first place first.</summary>
    public required IReadOnlyList<decimal> Places { get; init; }

    /// <summary>The bowlers paid from the fund; empty until staff enter them.</summary>
    public required IReadOnlyList<TournamentResultViewModel> Winners { get; init; }

    /// <summary>Whether the winners have been entered.</summary>
    public bool HasWinners => Winners.Count > 0;
}

/// <summary>One source of a side prize fund's money. A sponsor has a slug; NEBA has none.</summary>
public sealed record SidePrizeFundSourceViewModel(string Name, string? SponsorSlug, Uri? LogoUrl, decimal Amount);
