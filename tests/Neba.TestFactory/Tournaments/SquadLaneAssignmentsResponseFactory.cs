using Bogus;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

namespace Neba.TestFactory.Tournaments;

public static class SquadLaneAssignmentsResponseFactory
{
    public const string ValidSquadId = "01JX0000000000000000000002";
    public static readonly DateTimeOffset ValidStartsAt = new(2025, 10, 4, 9, 0, 0, TimeSpan.FromHours(-4));

    public static SquadLaneAssignmentsResponse Create(
        string? squadId = null,
        DateTimeOffset? startsAt = null,
        IReadOnlyCollection<LaneAssignmentResponse>? bowlers = null)
        => new()
        {
            SquadId = squadId ?? ValidSquadId,
            StartsAt = startsAt ?? ValidStartsAt,
            Bowlers = bowlers ?? [LaneAssignmentResponseFactory.Create()]
        };

    public static IReadOnlyCollection<SquadLaneAssignmentsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadLaneAssignmentsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            squadId: Ulid.BogusString(faker),
            startsAt: ValidStartsAt.AddHours(4 * i),
            bowlers: LaneAssignmentResponseFactory.Bogus(4, faker)))];
    }
}
