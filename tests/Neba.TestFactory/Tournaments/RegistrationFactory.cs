using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class RegistrationFactory
{
    public const int ValidLegacyId = 1;
    public static readonly RegistrationStatus ValidStatus = RegistrationStatus.Paid;

    // The squad and bowler must exist before the registration is saved, as with SquadScoreFactory.
    public static Registration Create(
        SquadId? squadId = null,
        BowlerId? bowlerId = null,
        RegistrationStatus? status = null,
        LaneAssignment? laneAssignment = null,
        BowlerMembershipId? bowlerMembershipId = null,
        int? legacyId = null,
        bool hasLane = true)
    {
        var result = Registration.CreateFromLegacy(
            legacyId ?? ValidLegacyId,
            squadId ?? SquadId.New(),
            bowlerId ?? BowlerId.New(),
            status ?? ValidStatus,
            hasLane ? laneAssignment ?? LaneAssignmentFactory.Create() : null,
            bowlerMembershipId);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create registration: {result.Errors[0].Description}")
            : result.Value;
    }

    public static IReadOnlyCollection<Registration> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        var lanes = LaneAssignmentFactory.Bogus(count, seed).ToArray();
        var firstLegacyId = faker.Random.Int(1, 100_000);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            squadId: new SquadId(Ulid.BogusString(faker)),
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            status: faker.PickRandom(RegistrationStatus.List.OrderBy(status => status.Value).ToArray()),
            laneAssignment: lanes[i],
            legacyId: firstLegacyId + i))];
    }
}