using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerFactory
{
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
        bool? isDeceased = null)
    {
        var bowler = new Bowler
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            WebsiteId = websiteId,
            LegacyId = legacyId,
            Gender = gender ?? Gender.Male,
            DateOfBirth = dateOfBirth ?? new DateOnly(2000, 5, 1),
            UsbcId = usbcId,
            Address = address,
            EmailAddress = emailAddress,
            LegacyAddressText = legacyAddressText
        };

        // IsDeceased has a private setter. Marking through the domain also reduces the address
        // to region and country and clears the email, the only state a deceased bowler can have.
        if (isDeceased ?? false)
        {
            bowler.MarkDeceased();
        }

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
            bowler.Address = faker.Random.Bool(0.8f) ? AddressFactory.BogusUs(faker) : null;
            bowler.EmailAddress = faker.Random.Bool(0.8f) ? EmailAddressFactory.Create(faker.Internet.Email()) : null;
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