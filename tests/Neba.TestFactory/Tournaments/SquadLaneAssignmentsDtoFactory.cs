using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListLaneAssignments;

namespace Neba.TestFactory.Tournaments;

public static class SquadLaneAssignmentsDtoFactory
{
    public const string ValidSquadId = "01JX0000000000000000000002";
    public static readonly DateTimeOffset ValidStartsAt = new(2025, 10, 4, 9, 0, 0, TimeSpan.FromHours(-4));

    internal static SquadLaneAssignmentsDto Create(
        SquadId? squadId = null,
        DateTimeOffset? startsAt = null,
        IReadOnlyCollection<LaneAssignmentDto>? bowlers = null)
        => new()
        {
            SquadId = squadId ?? new SquadId(ValidSquadId),
            StartsAt = startsAt ?? ValidStartsAt,
            Bowlers = bowlers ?? [LaneAssignmentDtoFactory.Create()]
        };

    internal static IReadOnlyCollection<SquadLaneAssignmentsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadLaneAssignmentsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            squadId: new SquadId(Ulid.BogusString(faker)),
            startsAt: ValidStartsAt.AddHours(4 * i),
            bowlers: LaneAssignmentDtoFactory.Bogus(4, faker)))];
    }
}
