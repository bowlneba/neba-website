using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Geography;

internal static class AddressMatchFactory
{
    public const string ValidFormattedAddress = "123 Main St, Hartford, CT 06103";
    public const string ValidConfidence = "High";
    public const string ValidMatchCode = "Good";
    public const string ValidType = "Address";

    public static AddressMatch Create(
        string? formattedAddress = null,
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null,
        Coordinates? coordinates = null,
        string? confidence = null,
        IReadOnlyCollection<string>? matchCodes = null,
        string? type = null)
        => new()
        {
            FormattedAddress = formattedAddress ?? ValidFormattedAddress,
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            CountryCode = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Coordinates = coordinates ?? AddressFactory.ValidCoordinates,
            Confidence = confidence ?? ValidConfidence,
            MatchCodes = matchCodes ?? [ValidMatchCode],
            Type = type ?? ValidType
        };

    internal static IReadOnlyCollection<AddressMatch> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var street = faker.Address.StreetAddress();
            var city = faker.Address.City();

            return Create(
                formattedAddress: $"{street}, {city}",
                street: street,
                city: city,
                postalCode: faker.Address.ZipCode("#####"),
                coordinates: Neba.Api.Geography.Coordinates.Create(faker.Address.Latitude(), faker.Address.Longitude()).Value,
                confidence: faker.PickRandom("High", "Medium", "Low"));
        })];
    }

    public static IReadOnlyCollection<AddressMatch> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
