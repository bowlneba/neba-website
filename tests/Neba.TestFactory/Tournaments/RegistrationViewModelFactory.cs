using Bogus;

using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class RegistrationViewModelFactory
{
    public const string ValidRegistrationId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Z";
    public const string ValidBowlerName = "Dave Smith";
    public const int ValidFirstLane = 11;
    public const string ValidSpotLetter = "A";

    private const string SpotLetters = "ABCDEFGH";

    public static RegistrationViewModel Create(
        string? registrationId = null,
        string? bowlerName = null,
        bool isPaid = true,
        int? firstLane = null,
        string? spotLetter = null,
        bool boughtMembership = false,
        bool isReentry = false,
        bool hallOfFame = false,
        bool hasLane = true,
        string? sideCutName = null,
        string? sideCutColor = null,
        bool sideCutUnknown = false)
        => new()
        {
            RegistrationId = registrationId ?? ValidRegistrationId,
            BowlerName = bowlerName ?? ValidBowlerName,
            IsPaid = isPaid,
            FirstLane = hasLane ? firstLane ?? ValidFirstLane : null,
            SpotLetter = hasLane ? spotLetter ?? ValidSpotLetter : null,
            BoughtMembership = boughtMembership,
            IsReentry = isReentry,
            HallOfFame = hallOfFame,
            SideCutName = sideCutName,
            SideCutColor = sideCutColor,
            SideCutUnknown = sideCutUnknown
        };

    public static IReadOnlyList<RegistrationViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        // Each bowler gets an ID and a spot of their own.
        return [.. Enumerable.Range(0, count).Select(i => Create(
            registrationId: faker.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
            bowlerName: faker.Name.FullName(),
            firstLane: ((i / SpotLetters.Length) * 2) + 1,
            spotLetter: SpotLetters[i % SpotLetters.Length].ToString()))];
    }
}