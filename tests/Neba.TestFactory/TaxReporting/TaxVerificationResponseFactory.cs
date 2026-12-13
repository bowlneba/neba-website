using Neba.Api.Contracts.TaxReporting.GetTaxProfile;

namespace Neba.TestFactory.TaxReporting;

public static class TaxVerificationResponseFactory
{
    public const string ValidByName = "staff@example.com";

    public static TaxVerificationResponse Create(
        DateTimeOffset? atUtc = null,
        string? byName = null,
        string? reason = null)
        => new()
        {
            AtUtc = atUtc ?? new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero),
            ByName = byName ?? ValidByName,
            Reason = reason
        };

    internal static IReadOnlyCollection<TaxVerificationResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            atUtc: faker.Date.BetweenOffset(
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)),
            byName: faker.Internet.Email(),
            reason: faker.Lorem.Sentence()))];
    }

    public static IReadOnlyCollection<TaxVerificationResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
