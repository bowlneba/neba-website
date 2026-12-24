using Bogus;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.TestFactory.LiveUpdates;

public static class TournamentChangedEventFactory
{
    public const string ValidKind = TournamentChangeKinds.Lanes;

    public static TournamentChangedEvent Create(string? kind = null)
        => new() { Kind = kind ?? ValidKind };

    public static IReadOnlyCollection<TournamentChangedEvent> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.PickRandom(TournamentChangeKinds.All.ToArray())))];
    }
}