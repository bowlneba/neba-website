using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerFactory
{
    public const int ValidSoftwareLegacyId = 100_001;
    public const string ValidWrittenAddressText = "123 MAIN ST, HARTFORD, CT 06103";
    public static readonly DateTimeOffset ValidSoftwareAddressStatusAt = new(2026, 12, 2, 15, 0, 0, TimeSpan.Zero);

    // A status gives the bowler a verified US address and a legacy ID unless passed; seed several with distinct
    // legacyId values. A status time without a status is ignored. A combination the domain refuses (Pending with an
    // unverified or non-US address) leaves the status null.
    public static Bowler Create(
        BowlerId? id = null,
        Name? name = null,
        int? websiteId = null,
        int? legacyId = null,
        Gender? gender = null,
        DateOnly? dateOfBirth = null,
        string? usbcId = null,
        Address? address = null,
        EmailAddress? emailAddress = null,
        string? legacyAddressText = null,
        bool? isDeceased = null,
        bool? addressCannotBeVerified = null,
        SoftwareAddressStatus? softwareAddressStatus = null,
        DateTimeOffset? softwareAddressStatusAt = null,
        string? softwarePreviousAddressText = null,
        bool hasGender = true,
        bool hasDateOfBirth = true)
    {
        var bowler = new Bowler
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            WebsiteId = websiteId,
            LegacyId = legacyId ?? (softwareAddressStatus is null ? null : ValidSoftwareLegacyId),
            Gender = hasGender ? gender ?? Gender.Male : null,
            DateOfBirth = hasDateOfBirth ? dateOfBirth ?? new DateOnly(2000, 5, 1) : null,
            UsbcId = usbcId
        };

        if (addressCannotBeVerified ?? false)
        {
            bowler.KeepTypedAddress(address ?? AddressFactory.CreateUsAddress(), cannotBeVerified: true);
        }
        else if (address is not null || softwareAddressStatus is not null)
        {
            bowler.ChangeAddress(address ?? AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        }

        if (emailAddress is not null)
        {
            bowler.ChangeEmailAddress(emailAddress);
        }

        if (softwarePreviousAddressText is null)
        {
            bowler.ChangeLegacyAddressText(legacyAddressText);
        }
        else
        {
            // The previous text is only set by recording a write over it.
            bowler.ChangeLegacyAddressText(softwarePreviousAddressText);
            bowler.RecordSoftwareAddressWritten(legacyAddressText ?? ValidWrittenAddressText, replacedText: null, stillCurrent: false);
        }

        if (softwareAddressStatus is not null)
        {
            var statusAt = softwareAddressStatusAt ?? ValidSoftwareAddressStatusAt;

            if (softwareAddressStatus == SoftwareAddressStatus.Pending && bowler.Address is { } current)
            {
                bowler.VerifyAddress(current, writeBackAvailable: true, statusAt);
            }
            else if (softwareAddressStatus == SoftwareAddressStatus.Failed)
            {
                bowler.MarkSoftwareSendFailed(statusAt);
            }
            else if (softwareAddressStatus == SoftwareAddressStatus.TooLong)
            {
                bowler.MarkSoftwareSendTooLong(statusAt);
            }
            else if (softwareAddressStatus == SoftwareAddressStatus.ChangedInSoftware)
            {
                bowler.MarkSoftwareSendChangedInSoftware(statusAt);
            }
        }

        // Last: marking clears everything a deceased bowler cannot have.
        if (isDeceased ?? false)
        {
            bowler.MarkDeceased();
        }

        // Seeding must not enqueue a send.
        bowler.ClearDomainEvents();

        return bowler;
    }

    internal static IReadOnlyCollection<Bowler> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var poolSeed = faker.Random.Int();
        var websiteIdPool = UniquePool.CreateNullable(
            Enumerable.Range(1, count).Select(i => (int?)i),
            poolSeed);
        var legacyIdPool = UniquePool.CreateNullable(
            Enumerable.Range(100_001, count).Select(i => (int?)i),
            poolSeed);
        var namePool = UniquePool.Create(NameFactory.Bogus(count, faker), poolSeed);

        var bowlers = Enumerable.Range(0, count).Select(_ => new Bowler
        {
            Id = new BowlerId(Ulid.BogusString(faker)),
            Name = namePool.GetNext(),
            WebsiteId = websiteIdPool.GetNextNullable(),
            LegacyId = legacyIdPool.GetNextNullable(),
            Gender = faker.PickRandom(Gender.List.ToArray()),
            DateOfBirth = faker.Date.PastDateOnly(faker.Random.Int(20, 80))
        }).ToList();

        // A second pass, so the values above stay what they were before contact details existed.
        // No bowler is deceased, so lists stay predictable.
        foreach (var bowler in bowlers)
        {
            if (faker.Random.Bool(0.8f))
            {
                bowler.ChangeAddress(AddressFactory.BogusUs(faker));
            }

            if (faker.Random.Bool(0.8f))
            {
                bowler.ChangeEmailAddress(EmailAddressFactory.Create(faker.Internet.Email()));
            }
        }

        return bowlers;
    }

    public static IReadOnlyCollection<Bowler> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}