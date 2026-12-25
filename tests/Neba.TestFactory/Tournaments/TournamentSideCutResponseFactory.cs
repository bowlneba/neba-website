using Neba.Api.Contracts.Tournaments.GetTournamentSideCuts;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSideCutResponseFactory
{
    public const int ValidPriority = 1;
    public const int ValidRatio = 7;

    public static TournamentSideCutResponse Create(
        string? sideCutId = null,
        int? priority = null,
        int? ratio = null)
        => new()
        {
            SideCutId = sideCutId ?? SideCutResponseFactory.ValidId,
            Priority = priority ?? ValidPriority,
            Ratio = ratio ?? ValidRatio
        };

    public static IReadOnlyCollection<TournamentSideCutResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new TournamentSideCutResponse
        {
            SideCutId = Ulid.BogusString(faker),
            Priority = faker.Random.Int(1, 3),
            Ratio = faker.Random.Int(4, 10)
        })];
    }
}