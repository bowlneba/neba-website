using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournamentSideCuts;

namespace Neba.TestFactory.Tournaments;

internal static class TournamentSideCutDtoFactory
{
    public static TournamentSideCutDto Create(
        SideCutId? sideCutId = null,
        int? priority = null,
        int? ratio = null)
        => new()
        {
            SideCutId = sideCutId ?? new SideCutId("01000000000000000000000001"),
            Priority = priority ?? 1,
            Ratio = ratio ?? 7
        };

    public static IReadOnlyCollection<TournamentSideCutDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new TournamentSideCutDto
        {
            SideCutId = new SideCutId(Ulid.BogusString(faker)),
            Priority = faker.Random.Int(1, 3),
            Ratio = faker.Random.Int(4, 10)
        })];
    }
}
