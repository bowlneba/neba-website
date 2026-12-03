using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.AddressLookups;

public static class AddressMatchResponseFactory
{
    public const string ValidFormattedAddress = "123 Main St, Hartford, CT 06103";
    public const string ValidConfidence = "High";
    public const string ValidMatchToken = "valid-match-token";

    public static AddressMatchResponse Create(
        string? formattedAddress = null,
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null,
        double? latitude = null,
        double? longitude = null,
        string? confidence = null,
        bool? isPartial = null,
        bool? canBeSelected = null,
        string? matchToken = null)
    {
        var selectable = canBeSelected ?? !(isPartial ?? false);

        return new()
        {
            FormattedAddress = formattedAddress ?? ValidFormattedAddress,
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            Confidence = confidence ?? ValidConfidence,
            IsPartial = isPartial ?? false,
            CanBeSelected = selectable,
            MatchToken = matchToken ?? (selectable ? ValidMatchToken : null)
        };
    }

    internal static IReadOnlyCollection<AddressMatchResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var street = faker.Address.StreetAddress();
            var city = faker.Address.City();
            var isPartial = faker.Random.Bool(0.2f);

            return Create(
                formattedAddress: $"{street}, {city}",
                street: street,
                city: city,
                postalCode: faker.Address.ZipCode("#####"),
                latitude: faker.Address.Latitude(),
                longitude: faker.Address.Longitude(),
                confidence: faker.PickRandom("High", "Medium", "Low"),
                isPartial: isPartial,
                matchToken: isPartial ? null : faker.Random.AlphaNumeric(32));
        })];
    }

    public static IReadOnlyCollection<AddressMatchResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
