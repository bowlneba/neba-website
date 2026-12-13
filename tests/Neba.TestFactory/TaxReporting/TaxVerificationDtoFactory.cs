using Neba.Api.Features.TaxReporting.GetTaxProfile;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxVerificationDtoFactory
{
    public static TaxVerificationDto Create(DateTimeOffset? atUtc = null, string? byName = null, string? reason = null)
        => new()
        {
            AtUtc = atUtc ?? BowlerTaxProfileFactory.ValidAt,
            ByName = byName ?? TaxHistoryDtoFactory.ValidByName,
            Reason = reason
        };

    public static IReadOnlyCollection<TaxVerificationDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            atUtc: BowlerTaxProfileFactory.ValidAt.AddDays(faker.Random.Int(0, 90)),
            reason: faker.Lorem.Sentence()))];
    }
}