using Bogus;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;

namespace Neba.TestFactory.LiveUpdates;

public static class LiveUpdateFactory
{
    public const string ValidTournamentId = "01JX0000000000000000000001";
    public const string ValidKind = TournamentChangeKinds.Lanes;

    internal static LiveUpdate Create(TournamentId? tournamentId = null, string? kind = null)
        => new(tournamentId ?? new TournamentId(ValidTournamentId), kind ?? ValidKind);

    internal static IReadOnlyCollection<LiveUpdate> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            kind: faker.PickRandom(TournamentChangeKinds.All.ToArray())))];
    }
}