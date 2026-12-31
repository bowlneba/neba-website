namespace Neba.Api.Features.Tournaments.LineageReports;

/// <summary>One squad's row on the printed statement.</summary>
internal sealed record LineageSheetSquad(
    DateTimeOffset StartsAt, int Entries, int? GamesPerSquad, int GamesNotFinished, int? Games, bool IsProjected);

/// <summary>What the printed lineage statement says.</summary>
internal sealed record LineageSheet
{
    public required string TournamentName { get; init; }
    public required string? BowlingCenterName { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required byte[]? Logo { get; init; }
    public required DateTimeOffset PrintedAt { get; init; }
    public required bool IsEstimate { get; init; }
    public required int Entries { get; init; }

    /// <summary>Baker only.</summary>
    public required int? Teams { get; init; }
    public required int? GamesPerSquad { get; init; }
    public required int GamesNotFinished { get; init; }
    public required int? QualifyingGames { get; init; }
    public required int? FinalsGames { get; init; }

    /// <summary>Set only when the finals games are projected.</summary>
    public required int? FinalistCount { get; init; }
    public required decimal? Rate { get; init; }
    public required decimal? TrophyDonation { get; init; }

    /// <summary>Empty when games by squad are not asked for.</summary>
    public required IReadOnlyList<LineageSheetSquad> Squads { get; init; }
}
