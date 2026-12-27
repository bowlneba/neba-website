namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

/// <summary>One squad's entries. <paramref name="Scored"/> arrives in name order, which breaks full ties.</summary>
internal sealed record SquadField(
    SquadId SquadId,
    IReadOnlyCollection<Ulid> PaidCompetitors,
    IReadOnlyList<CompetitorGames> Scored);
