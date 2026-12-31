namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>The figures of an official lineage statement.</summary>
public sealed record OfficialLineageResponse
{
    /// <summary>Paying bowlers.</summary>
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

    /// <summary>The rate used.</summary>
    public required decimal Rate { get; init; }

    /// <summary>The donation taken off, if any.</summary>
    public decimal? TrophyDonation { get; init; }

    /// <summary>Games times rate.</summary>
    public required decimal Lineage { get; init; }

    /// <summary>What NEBA pays the center.</summary>
    public required decimal AmountOwed { get; init; }

    /// <summary>Whether any game was still projected.</summary>
    public required bool IncludesProjection { get; init; }

    /// <summary>When the statement was made.</summary>
    public required DateTimeOffset MadeAtUtc { get; init; }

    /// <summary>The saved PDF; null when there is no file.</summary>
    public string? ArtifactId { get; init; }
}
