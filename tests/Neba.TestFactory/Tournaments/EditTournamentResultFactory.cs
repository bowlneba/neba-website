using Neba.Api.Features.Tournaments.EditTournament;

namespace Neba.TestFactory.Tournaments;

internal static class EditTournamentResultFactory
{
    public const bool ValidSideCutsDeleted = false;

    public static EditTournamentResult Create(bool? sideCutsDeleted = null)
        => new() { SideCutsDeleted = sideCutsDeleted ?? ValidSideCutsDeleted };

    public static IReadOnlyCollection<EditTournamentResult> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Bool()))];
    }
}