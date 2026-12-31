using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments.Domain.Lineage;

/// <summary>Where a count of games came from.</summary>
internal enum LineageSource { Bowled, Projected, Typed, Unknown }

/// <summary>A squad's paid entries and imported scores.</summary>
internal sealed record LineageSquadFacts(
    SquadId SquadId,
    DateTimeOffset BowlingDateTimeUtc,
    IReadOnlyCollection<Ulid> PaidBowlers,
    IReadOnlyCollection<CompetitorGames> Scored);

/// <summary>What match play and the cut rules say about the finals.</summary>
/// <param name="BowledGames">Match play game scores. Forfeits and roll-offs have none.</param>
/// <param name="IsDecided">No match is left to decide who wins.</param>
/// <param name="IsMissingScores">Someone who had to bowl has no score.</param>
/// <param name="FinalistCount">Null when neither match play nor the cut rules say.</param>
internal sealed record LineageFinalsFacts(int BowledGames, bool IsDecided, bool IsMissingScores, int? FinalistCount);

/// <summary>Everything a tournament's lineage games are worked out from.</summary>
internal sealed record LineageFacts(
    TournamentType TournamentType,
    TournamentStatus Status,
    short? GamesPerSquad,
    IReadOnlyList<LineageSquadFacts> Squads,
    LineageFinalsFacts Finals,
    int? TypedFinalsGames,
    DateTimeOffset Now);
