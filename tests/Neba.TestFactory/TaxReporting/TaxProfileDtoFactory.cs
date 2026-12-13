using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetTaxProfile;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxProfileDtoFactory
{
    public const int ValidTriesLeft = 2;
    public const uint ValidVersion = 1234;

    public static TaxProfileDto Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        bool? hasSoftwareRecord = null,
        string? status = null,
        string? owner = null,
        int? triesLeft = null,
        DateTimeOffset? canTryAgainAtUtc = null,
        string? lastErrorCode = null,
        IReadOnlyCollection<string>? differences = null,
        TaxVerificationDto? verification = null,
        IReadOnlyCollection<TaxHistoryDto>? history = null,
        uint? version = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            HasSoftwareRecord = hasSoftwareRecord ?? true,
            Status = status ?? TinStatusValues.Unverified,
            Owner = owner ?? NameOwnerValues.Software,
            TriesLeft = triesLeft ?? ValidTriesLeft,
            CanTryAgainAtUtc = canTryAgainAtUtc,
            LastErrorCode = lastErrorCode,
            Differences = differences ?? [],
            Verification = verification,
            History = history ?? [],
            Version = version ?? ValidVersion
        };

    // Verified rows are website-owned and carry a verification and one history entry.
    internal static IReadOnlyCollection<TaxProfileDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var at = BowlerTaxProfileFactory.ValidAt.AddDays(faker.Random.Int(0, 90));

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
                status: TinStatusValues.ManuallyVerified,
                owner: NameOwnerValues.Website,
                differences: [OwnedFieldValues.LastName],
                verification: new TaxVerificationDto { AtUtc = at, ByName = "staff@example.com", Reason = faker.Lorem.Sentence() },
                history:
                [
                    new TaxHistoryDto
                    {
                        Action = TaxProfileActionValues.ManuallyVerified,
                        Reason = faker.Lorem.Sentence(),
                        ByName = "staff@example.com",
                        AtUtc = at
                    }
                ],
                version: faker.Random.UInt(1, 10_000));
        })];
    }

    public static IReadOnlyCollection<TaxProfileDto> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
