using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.ListNonRenewals;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Memberships;

internal static class NonRenewalDtoFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGHJK";
    public const int ValidTournaments = 7;

    public static NonRenewalDto Create(BowlerId? bowlerId = null, Name? name = null, int? tournaments = null)
        => new()
        {
            BowlerId = bowlerId ?? new BowlerId(ValidBowlerId),
            Name = name ?? NameFactory.Create(),
            Tournaments = tournaments ?? ValidTournaments
        };

    // Correlation: most tournaments first, as the list orders them; never under the 3 that put a bowler on it.
    internal static IReadOnlyCollection<NonRenewalDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var names = NameFactory.Bogus(count, faker).ToArray();

        return [.. Enumerable.Range(0, count).Select(i => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            name: names[i],
            tournaments: count - i + 2))];
    }

    public static IReadOnlyCollection<NonRenewalDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
