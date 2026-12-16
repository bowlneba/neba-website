using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;

namespace Neba.TestFactory.TaxReporting;

public static class TaxProfileResponseFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGHJK";
    public const string ValidFirstName = "David";
    public const string ValidLastName = "Smith";
    public const int ValidTriesLeft = 2;
    public const uint ValidVersion = 1234;

    public static TaxProfileResponse Create(
        string? bowlerId = null,
        bool? hasSoftwareRecord = null,
        string? firstName = null,
        string? lastName = null,
        string? middleName = null,
        string? suffix = null,
        string? nickname = null,
        string? status = null,
        string? owner = null,
        int? triesLeft = null,
        DateTimeOffset? canTryAgainAtUtc = null,
        string? lastErrorCode = null,
        IReadOnlyCollection<string>? differences = null,
        TaxVerificationResponse? verification = null,
        IReadOnlyCollection<TaxHistoryResponse>? history = null,
        uint? version = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            HasSoftwareRecord = hasSoftwareRecord ?? true,
            FirstName = firstName ?? ValidFirstName,
            LastName = lastName ?? ValidLastName,
            MiddleName = middleName,
            Suffix = suffix,
            Nickname = nickname,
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

    internal static IReadOnlyCollection<TaxProfileResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: Ulid.BogusString(faker),
            firstName: faker.Name.FirstName(),
            lastName: faker.Name.LastName(),
            version: faker.Random.UInt(1, 10_000)))];
    }

    public static IReadOnlyCollection<TaxProfileResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}