using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;

namespace Neba.TestFactory.TaxReporting;

public static class TaxHistoryResponseFactory
{
    public const string ValidReason = "Checked against the card";
    public const string ValidByName = "staff@example.com";

    public static TaxHistoryResponse Create(
        string? action = null,
        string? reason = null,
        string? byName = null,
        DateTimeOffset? atUtc = null)
        => new()
        {
            Action = action ?? TaxProfileActionValues.ManuallyVerified,
            Reason = reason ?? ValidReason,
            ByName = byName ?? ValidByName,
            AtUtc = atUtc ?? new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)
        };

    internal static IReadOnlyCollection<TaxHistoryResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            reason: faker.Lorem.Sentence(),
            byName: faker.Internet.Email(),
            atUtc: faker.Date.BetweenOffset(
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero))))];
    }

    public static IReadOnlyCollection<TaxHistoryResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
