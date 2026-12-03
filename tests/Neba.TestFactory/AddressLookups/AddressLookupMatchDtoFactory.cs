using Neba.Api.Contacts.Domain;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Geography;

namespace Neba.TestFactory.AddressLookups;

internal static class AddressLookupMatchDtoFactory
{
    public const string ValidMatchToken = "valid-match-token";

    // A partial match cannot be picked and carries no token.
    public static AddressLookupMatchDto Create(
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
            FormattedAddress = formattedAddress ?? AddressMatchFactory.ValidFormattedAddress,
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            Confidence = confidence ?? AddressMatchFactory.ValidConfidence,
            IsPartial = isPartial ?? false,
            CanBeSelected = selectable,
            MatchToken = matchToken ?? (selectable ? ValidMatchToken : null)
        };
    }

    internal static IReadOnlyCollection<AddressLookupMatchDto> Bogus(int count, Faker faker)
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

    public static IReadOnlyCollection<AddressLookupMatchDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
