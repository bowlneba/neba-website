namespace Neba.Api.Features.Tournaments.Domain.Lineage;

/// <summary>The games one squad is billed for.</summary>
internal sealed record LineageSquadGames(
    SquadId SquadId,
    DateTimeOffset StartsAtUtc,
    int Entries,
    int? GamesPerSquad,
    int GamesNotFinished,
    int? Games,
    LineageSource Source,
    int? Teams = null);

/// <summary>The games a tournament is billed for.</summary>
internal sealed record LineageGames(
    IReadOnlyList<LineageSquadGames> Squads,
    int? FinalsGames,
    LineageSource FinalsSource,
    bool CanTypeFinalsGames,
    int? FinalistCount)
{
    public int Entries => Squads.Sum(s => s.Entries);

    // One number for the statement; null when the squads differ.
    public int? GamesPerSquad
        => Squads.Count > 0 && Squads.All(s => s.GamesPerSquad == Squads[0].GamesPerSquad)
            ? Squads[0].GamesPerSquad
            : null;

    // Baker only.
    public int? Teams => Squads.Any(s => s.Teams is not null) ? Squads.Sum(s => s.Teams ?? 0) : null;

    public int GamesNotFinished => Squads.Sum(s => s.GamesNotFinished);

    public int? QualifyingGames => Squads.Any(s => s.Games is null) ? null : Squads.Sum(s => s.Games!.Value);

    public int? TotalGames => QualifyingGames + FinalsGames;

    public bool IsFinal
        => Squads.Count > 0
            && Squads.All(s => s.Source == LineageSource.Bowled)
            && FinalsSource is LineageSource.Bowled or LineageSource.Typed;
}
