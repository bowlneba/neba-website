using Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;

namespace Neba.TestFactory.Tournaments;

public static class SetTournamentSideCutsRequestFactory
{
    public const string ValidTournamentId = "01000000000000000000000001";

    public static SetTournamentSideCutsRequest Create(
        string? id = null,
        IReadOnlyCollection<SetTournamentSideCutInput>? sideCuts = null)
        => new()
        {
            Id = id ?? ValidTournamentId,
            SideCuts = sideCuts ?? [SetTournamentSideCutInputFactory.Create()]
        };

    public static IReadOnlyCollection<SetTournamentSideCutsRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SetTournamentSideCutsRequest
        {
            Id = Ulid.BogusString(faker),
            SideCuts = SetTournamentSideCutInputFactory.Bogus(2, faker.Random.Int())
        })];
    }
}
