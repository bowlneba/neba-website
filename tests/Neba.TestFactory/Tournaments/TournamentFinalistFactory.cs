using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class TournamentFinalistFactory
{
    public static TournamentFinalist Create(BowlerId? bowlerId = null, int? seed = null)
    {
        var result = TournamentFinalist.Create(bowlerId ?? BowlerId.New(), seed);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create tournament finalist: {result.Errors[0].Description}")
            : result.Value;
    }

    public static IReadOnlyCollection<TournamentFinalist> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count)
            .Select(i => Create(new BowlerId(Ulid.BogusString(faker)), i + 1))];
    }
}
