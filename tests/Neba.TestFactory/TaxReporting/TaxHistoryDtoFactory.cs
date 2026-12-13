using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.GetTaxProfile;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxHistoryDtoFactory
{
    public const string ValidReason = "Checked the card";
    public const string ValidByName = "staff@example.com";

    public static TaxHistoryDto Create(
        string? action = null, string? reason = null, string? byName = null, DateTimeOffset? atUtc = null)
        => new()
        {
            Action = action ?? TaxProfileActionValues.ManuallyVerified,
            Reason = reason ?? ValidReason,
            ByName = byName ?? ValidByName,
            AtUtc = atUtc ?? BowlerTaxProfileFactory.ValidAt
        };

    public static IReadOnlyCollection<TaxHistoryDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            reason: faker.Lorem.Sentence(),
            atUtc: BowlerTaxProfileFactory.ValidAt.AddDays(faker.Random.Int(0, 90))))];
    }
}