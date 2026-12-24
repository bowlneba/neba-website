using Bogus;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

namespace Neba.TestFactory.Tournaments;

public static class LaneAssignmentResponseFactory
{
    public const int ValidLaneNumber = 12;
    public const string ValidSpotLetter = "A";
    public const string ValidBowlerName = "Dave Smith";

    // One letter is used once on a pair of lanes.
    private const string SpotLetters = "ABCDEFGH";

    public static LaneAssignmentResponse Create(
        int? laneNumber = null,
        string? spotLetter = null,
        string? bowlerName = null)
        => new()
        {
            LaneNumber = laneNumber ?? ValidLaneNumber,
            SpotLetter = spotLetter ?? ValidSpotLetter,
            BowlerName = bowlerName ?? ValidBowlerName
        };

    public static IReadOnlyCollection<LaneAssignmentResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<LaneAssignmentResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        var firstPair = faker.Random.Int(0, 10);

        // Each bowler gets a spot of their own.
        return [.. Enumerable.Range(0, count).Select(i => Create(
            laneNumber: ((firstPair + (i / SpotLetters.Length)) * 2) + 1,
            spotLetter: SpotLetters[i % SpotLetters.Length].ToString(),
            bowlerName: faker.Name.FullName()))];
    }
}