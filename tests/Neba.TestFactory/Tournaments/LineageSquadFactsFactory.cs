using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class LineageSquadFactsFactory
{
    public static readonly DateTimeOffset ValidBowlingDateTimeUtc = new(2026, 10, 3, 14, 0, 0, TimeSpan.Zero);

    /// <summary>A squad with no entries and no scores by default.</summary>
    internal static LineageSquadFacts Create(
        SquadId? squadId = null,
        DateTimeOffset? bowlingDateTimeUtc = null,
        IReadOnlyCollection<Ulid>? paidBowlers = null,
        IReadOnlyCollection<CompetitorGames>? scored = null)
        => new(
            squadId ?? SquadId.New(),
            bowlingDateTimeUtc ?? ValidBowlingDateTimeUtc,
            paidBowlers ?? [],
            scored ?? []);

    internal static IReadOnlyCollection<LineageSquadFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            squadId: new SquadId(Ulid.BogusString(faker)),
            bowlingDateTimeUtc: ValidBowlingDateTimeUtc.AddHours(i),
            scored: CompetitorGamesFactory.Bogus(faker.Random.Int(5, 30), faker)))];
    }
}
