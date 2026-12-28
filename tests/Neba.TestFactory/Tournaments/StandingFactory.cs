using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class StandingFactory
{
    /// <summary>A bowler with a finished five-game squad by default.</summary>
    /// <param name="competitorId">A new id when null.</param>
    /// <param name="games">Five games of 200 when null.</param>
    /// <param name="advances">False when null.</param>
    /// <param name="advancedInSquadId">The earlier squad advanced from; none when null.</param>
    internal static Standing Create(
        Ulid? competitorId = null,
        IReadOnlyList<GameScore>? games = null,
        bool? advances = null,
        SquadId? advancedInSquadId = null)
        => new(
            competitorId ?? Ulid.NewUlid(),
            games ?? CompetitorGamesFactory.Create().Games,
            advances ?? false,
            advancedInSquadId);

    internal static IReadOnlyCollection<Standing> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<Standing> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            competitorId: Ulid.Parse(Ulid.BogusString(faker), System.Globalization.CultureInfo.InvariantCulture),
            advances: faker.Random.Bool()))];
    }
}