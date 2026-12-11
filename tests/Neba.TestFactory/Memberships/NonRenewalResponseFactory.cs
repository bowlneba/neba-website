using Neba.Api.Contracts.Memberships.ListNonRenewals;

namespace Neba.TestFactory.Memberships;

public static class NonRenewalResponseFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGHJK";
    public const string ValidBowlerName = "Pell, Marcus";
    public const int ValidTournaments = 7;

    public static NonRenewalResponse Create(string? bowlerId = null, string? bowlerName = null, int? tournaments = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = bowlerName ?? ValidBowlerName,
            Tournaments = tournaments ?? ValidTournaments
        };

    // Correlation: most tournaments first, as the list orders them; never under the 3 that put a bowler on it.
    internal static IReadOnlyCollection<NonRenewalResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            bowlerId: Ulid.BogusString(faker),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            tournaments: count - i + 2))];
    }

    public static IReadOnlyCollection<NonRenewalResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
