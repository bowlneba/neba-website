using Bogus;

using Neba.Api.Features.Tournaments.Domain;

using Match = Neba.Api.Features.Tournaments.Domain.Match;

namespace Neba.TestFactory.Tournaments;

public static class MatchFactory
{
    public const short ValidRound = 2;
    public const short ValidMatchNumber = 1;
    public const short ValidAdvancingCount = 1;

    public static Match Create(
        MatchBracketSide? bracketSide = null,
        short? round = null,
        short? matchNumber = null,
        short? advancingCount = null,
        IReadOnlyCollection<MatchCompetitor>? competitors = null)
    {
        var result = Match.Create(
            bracketSide,
            round ?? ValidRound,
            matchNumber ?? ValidMatchNumber,
            advancingCount ?? ValidAdvancingCount);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Failed to create match: {result.Errors[0].Description}");
        }

        foreach (var competitor in competitors ?? [])
        {
            var added = result.Value.AddCompetitor(competitor);
            if (added.IsError)
            {
                throw new InvalidOperationException($"Failed to add match competitor: {added.Errors[0].Description}");
            }
        }

        return result.Value;
    }

    public static IReadOnlyCollection<Match> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        var round = faker.PickRandom<short>(2, 4, 8, 16);

        return [.. Enumerable.Range(0, count).Select(i => Create(round: round, matchNumber: (short)(i + 1)))];
    }
}
