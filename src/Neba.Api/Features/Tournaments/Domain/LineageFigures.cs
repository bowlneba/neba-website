namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The figures of an official lineage statement, kept as they were when it was made.</summary>
public sealed record LineageFigures
{
    /// <summary>Paying bowlers, counted once for each squad.</summary>
    public required int Entries { get; init; }
    /// <summary>Qualifying games in each squad; null when the squads differ.</summary>
    public int? GamesPerSquad { get; init; }
    /// <summary>Qualifying games paid for but not bowled.</summary>
    public required int GamesNotFinished { get; init; }
    /// <summary>Qualifying games billed.</summary>
    public required int QualifyingGames { get; init; }
    /// <summary>Finals games billed.</summary>
    public required int FinalsGames { get; init; }
    /// <summary>All games billed.</summary>
    public required int TotalGames { get; init; }
    /// <summary>The lineage rate used.</summary>
    public required decimal Rate { get; init; }
    /// <summary>The trophy donation taken off, if any.</summary>
    public decimal? TrophyDonation { get; init; }
    /// <summary>Whether any game was still projected.</summary>
    public bool IncludesProjection { get; init; }
    /// <summary>When the statement was made.</summary>
    public required DateTimeOffset MadeAtUtc { get; init; }
    /// <summary>The saved PDF; null for figures loaded without one.</summary>
    public TournamentArtifactId? ArtifactId { get; init; }

    /// <summary>Games times rate, before the donation.</summary>
    public decimal Lineage => AmountFor(TotalGames, Rate);
    /// <summary>What NEBA pays the center.</summary>
    public decimal AmountOwed => Owed(Lineage, TrophyDonation);

    /// <summary>The lineage for a number of games.</summary>
    public static decimal AmountFor(int games, decimal rate) => games * rate;
    /// <summary>The lineage less the donation, never below zero.</summary>
    public static decimal Owed(decimal lineage, decimal? donation) => Math.Max(lineage - (donation ?? 0m), 0m);
}
