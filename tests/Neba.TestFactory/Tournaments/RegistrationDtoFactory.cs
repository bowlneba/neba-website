using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

internal static class RegistrationDtoFactory
{
    public const string ValidRegistrationId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Z";
    public const string ValidBowlerId = "01JZ8K3M4N5P6Q7R8S9T0V1W30";
    public const string ValidBowlerName = "Dave Smith";
    public const string ValidStatus = "Paid";
    public const int ValidLaneNumber = 12;
    public const string ValidSpotLetter = "A";

    // One letter is used once on a pair of lanes.
    private const string SpotLetters = "ABCDEFGH";

    internal static RegistrationDto Create(
        RegistrationId? id = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? status = null,
        int? laneNumber = null,
        string? spotLetter = null,
        bool boughtMembership = false,
        bool isReentry = false,
        bool hallOfFame = false,
        bool hasLane = true,
        SideCutId? sideCutId = null,
        bool sideCutUnknown = false)
        => new()
        {
            Id = id ?? new RegistrationId(ValidRegistrationId),
            BowlerId = bowlerId ?? new BowlerId(ValidBowlerId),
            BowlerName = bowlerName ?? ValidBowlerName,
            Status = status ?? ValidStatus,
            LaneNumber = hasLane ? laneNumber ?? ValidLaneNumber : null,
            SpotLetter = hasLane ? spotLetter ?? ValidSpotLetter : null,
            BoughtMembership = boughtMembership,
            IsReentry = isReentry,
            HallOfFame = hallOfFame,
            SideCutId = sideCutId,
            SideCutUnknown = sideCutUnknown
        };

    internal static IReadOnlyCollection<RegistrationDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        // Each bowler gets a spot of their own.
        return [.. Enumerable.Range(0, count).Select(i => Create(
            id: new RegistrationId("0" + faker.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ")[1..]),
            bowlerId: new BowlerId("0" + faker.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ")[1..]),
            bowlerName: faker.Name.FullName(),
            laneNumber: ((i / SpotLetters.Length) * 2) + 1,
            spotLetter: SpotLetters[i % SpotLetters.Length].ToString(),
            // One row in a side cut and one unknown, without drawing from the faker.
            sideCutId: i % 3 == 0 ? new SideCutId(SideCutDtoFactory.ValidId) : null,
            sideCutUnknown: i % 3 == 1))];
    }
}