using Neba.Api.Contacts.Domain;
using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacyBowlerRowFactory
{
    public const int ValidId = 100_001;
    public const string ValidFirstName = "David";
    public const string ValidLastName = "Smith";
    public const int ValidGender = 0; // Male in the Software
    public const string ValidStreet = "123 Main St";
    public const string ValidCity = "Hartford";
    public const string ValidState = "CT";
    public const string ValidZip = "06103";
    public const string ValidCanadianState = "ON";
    public const string ValidCanadianPostalCode = "K1A 0B1";
    public const string ValidEmail = "test@domain.com";
    public const bool ValidDeceased = false;

    /// <summary>The Software's ZIP for a bowler outside the US; the real address is in the street line.</summary>
    public const string StandInZip = "99999";

    public static LegacyBowlerRow Create(
        int? id = null,
        string? firstName = null,
        string? middleInitial = null,
        string? lastName = null,
        string? suffix = null,
        int? gender = null,
        DateTime? dateOfBirth = null,
        string? usbcId = null,
        string? street = null,
        string? city = null,
        string? state = null,
        string? zip = null,
        string? email = null,
        bool? deceased = null)
        => new(
            Id: id ?? ValidId,
            FirstName: firstName ?? ValidFirstName,
            MiddleInitial: middleInitial,
            LastName: lastName ?? ValidLastName,
            Suffix: suffix,
            Gender: gender ?? ValidGender,
            DateOfBirth: dateOfBirth,
            UsbcId: usbcId,
            Street: street ?? ValidStreet,
            City: city ?? ValidCity,
            State: state ?? ValidState,
            Zip: zip ?? ValidZip,
            Email: email ?? ValidEmail,
            Deceased: deceased ?? ValidDeceased);

    /// <summary>A row with no address or email, as the Software stores it: empty strings in NOT NULL columns.</summary>
    public static LegacyBowlerRow CreateBlankContact(int? id = null, bool? deceased = null)
        => Create(id: id, street: string.Empty, city: string.Empty, state: string.Empty, zip: string.Empty, email: string.Empty, deceased: deceased);

    internal static IReadOnlyCollection<LegacyBowlerRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var referenceDate = new DateTime(2008, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            id: ValidId + index,
            firstName: faker.Name.FirstName(),
            lastName: faker.Name.LastName(),
            gender: faker.Random.Int(0, 1),
            dateOfBirth: faker.Date.Past(60, referenceDate).Date,
            street: faker.Address.StreetAddress(),
            city: faker.Address.City(),
            state: faker.PickRandom(UsState.List.ToArray()).Value,
            zip: faker.Address.ZipCode("#####"),
            email: faker.Internet.Email()))];
    }

    public static IReadOnlyCollection<LegacyBowlerRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
