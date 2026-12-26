using Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;

namespace Neba.TestFactory.Tournaments;

public static class SetTournamentSideCutInputFactory
{
    public const int ValidPriority = 1;
    public const int ValidRatio = 7;

    public static SetTournamentSideCutInput Create(
        string? sideCutId = null,
        int? priority = null,
        int? ratio = null)
        => new()
        {
            SideCutId = sideCutId ?? SideCutResponseFactory.ValidId,
            Priority = priority ?? ValidPriority,
            Ratio = ratio ?? ValidRatio
        };

    public static IReadOnlyCollection<SetTournamentSideCutInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SetTournamentSideCutInput
        {
            SideCutId = Ulid.BogusString(faker),
            Priority = faker.Random.Int(1, 3),
            Ratio = faker.Random.Int(4, 10)
        })];
    }
}