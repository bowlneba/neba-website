using Bogus;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

namespace Neba.TestFactory.Tournaments;

public static class LaneAssignmentsResponseFactory
{
    public static LaneAssignmentsResponse Create(
        bool? hasEnded = null,
        IReadOnlyCollection<SquadLaneAssignmentsResponse>? squads = null)
        => new()
        {
            HasEnded = hasEnded ?? false,
            Squads = squads ?? [SquadLaneAssignmentsResponseFactory.Create()]
        };

    public static IReadOnlyCollection<LaneAssignmentsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<LaneAssignmentsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squads: SquadLaneAssignmentsResponseFactory.Bogus(2, faker)))];
    }
}
