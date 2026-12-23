using Bogus;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class LaneAssignmentFactory
{
    public const short ValidLaneNumber = 12;
    public const string ValidSpotLetter = "A";

    public static LaneAssignment Create(short? laneNumber = null, string? spotLetter = null)
    {
        var result = LaneAssignment.Create(
            laneNumber ?? ValidLaneNumber,
            spotLetter ?? ValidSpotLetter);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create lane assignment: {result.Errors[0].Description}")
            : result.Value;
    }

    public static IReadOnlyCollection<LaneAssignment> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            laneNumber: faker.Random.Short(1, LaneAssignment.MaxLaneNumber),
            spotLetter: faker.PickRandom("A", "B", "C", "D")))];
    }
}
