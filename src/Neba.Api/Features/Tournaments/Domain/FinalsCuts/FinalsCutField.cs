using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments.Domain.FinalsCuts;

/// <summary>One entry in a squad: a paid registration, or a score with no registration.</summary>
/// <remarks>
/// <c>CompetitorId</c>: A bowler's id here, and a team's later. <c>PoolFits</c>: For each side cut pool, whether
/// this entry fits it on the squad's date; null when the record cannot say.
/// </remarks>
internal sealed record FinalsCutEntry(Ulid CompetitorId, IReadOnlyList<bool?> PoolFits);

/// <summary>A squad's standings and everyone entered in it.</summary>
internal sealed record FinalsCutSquad(SquadStandings Standings, IReadOnlyList<FinalsCutEntry> Entries);

/// <summary>What the finals cut is worked out from.</summary>
/// <remarks>
/// <c>Squads</c>: In bowling order. <c>FinalsRatio</c>: Entries for each finals place; null when there is no at-
/// large cut. <c>PoolRatios</c>: The ratio of each side cut pool, in priority order. <c>NameOrder</c>: Every
/// competitor in name order, which settles full ties.
/// </remarks>
internal sealed record FinalsCutField(
    IReadOnlyList<FinalsCutSquad> Squads,
    decimal SquadCutRatio,
    decimal? FinalsRatio,
    IReadOnlyList<int> PoolRatios,
    IReadOnlyList<Ulid> NameOrder);
