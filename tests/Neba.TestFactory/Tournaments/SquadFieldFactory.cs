using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class SquadFieldFactory
{
    internal static SquadField Create(
        SquadId? squadId = null,
        IReadOnlyCollection<Ulid>? paidCompetitors = null,
        IReadOnlyList<CompetitorGames>? scored = null)
        => new(
            squadId ?? SquadId.New(),
            paidCompetitors ?? [],
            scored ?? [CompetitorGamesFactory.Create()]);

    internal static IReadOnlyCollection<SquadField> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadField> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squadId: new SquadId(Ulid.BogusString(faker)),
            scored: [.. CompetitorGamesFactory.Bogus(10, faker)]))];
    }
}
