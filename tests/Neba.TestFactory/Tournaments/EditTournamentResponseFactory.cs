using Neba.Api.Contracts.Tournaments.EditTournament;

namespace Neba.TestFactory.Tournaments;

public static class EditTournamentResponseFactory
{
    public const bool ValidSideCutsDeleted = false;

    public static EditTournamentResponse Create(bool? sideCutsDeleted = null)
        => new() { SideCutsDeleted = sideCutsDeleted ?? ValidSideCutsDeleted };

    public static IReadOnlyCollection<EditTournamentResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Bool()))];
    }
}