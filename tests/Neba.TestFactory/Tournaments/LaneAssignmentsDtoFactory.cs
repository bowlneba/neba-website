using Bogus;

using Neba.Api.Features.Tournaments.ListLaneAssignments;

namespace Neba.TestFactory.Tournaments;

public static class LaneAssignmentsDtoFactory
{
    internal static LaneAssignmentsDto Create(
        bool? hasEnded = null,
        IReadOnlyCollection<SquadLaneAssignmentsDto>? squads = null)
        => new()
        {
            HasEnded = hasEnded ?? false,
            Squads = squads ?? [SquadLaneAssignmentsDtoFactory.Create()]
        };

    internal static IReadOnlyCollection<LaneAssignmentsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<LaneAssignmentsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squads: SquadLaneAssignmentsDtoFactory.Bogus(2, faker)))];
    }
}
