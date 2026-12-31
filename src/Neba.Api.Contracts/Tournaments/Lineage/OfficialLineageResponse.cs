namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>The figures of an official lineage statement.</summary>
public sealed record OfficialLineageResponse
{
    /// <summary>Paying bowlers.</summary>
    /// <example>130</example>
    public required int Entries { get; init; }

    /// <summary>Qualifying games in each squad; null when the squads differ.</summary>
    /// <example>5</example>
    public int? GamesPerSquad { get; init; }

    /// <summary>Qualifying games paid for but not bowled.</summary>
    /// <example>2</example>
    public required int GamesNotFinished { get; init; }

    /// <summary>Qualifying games billed.</summary>
    /// <example>648</example>
    public required int QualifyingGames { get; init; }

    /// <summary>Finals games billed.</summary>
    /// <example>62</example>
    public required int FinalsGames { get; init; }

    /// <summary>All games billed.</summary>
    /// <example>710</example>
    public required int TotalGames { get; init; }

    /// <summary>The rate used.</summary>
    /// <example>3.50</example>
    public required decimal Rate { get; init; }

    /// <summary>The donation taken off, if any.</summary>
    /// <example>50</example>
    public decimal? TrophyDonation { get; init; }

    /// <summary>Games times rate.</summary>
    /// <example>2485.00</example>
    public required decimal Lineage { get; init; }

    /// <summary>What NEBA pays the center.</summary>
    /// <example>2435.00</example>
    public required decimal AmountOwed { get; init; }

    /// <summary>Whether any game was still projected.</summary>
    /// <example>false</example>
    public required bool IncludesProjection { get; init; }

    /// <summary>When the statement was made.</summary>
    /// <example>2026-10-18T18:14:00+00:00</example>
    public required DateTimeOffset MadeAtUtc { get; init; }

    /// <summary>The saved PDF; null when there is no file.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W4A</example>
    public string? ArtifactId { get; init; }
}