using Bogus;

using Neba.Api.Contacts.Domain;
using Neba.TestFactory.Contact;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class AddressFormModelFactory
{
    public const string ValidUnit = "";

    public static AddressFormModel Create(
        string? street = null,
        string? unit = null,
        string? city = null,
        Country? country = null,
        string? region = null,
        string? postalCode = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit ?? ValidUnit,
            City = city ?? AddressFactory.ValidCity,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode
        };

    internal static IReadOnlyCollection<AddressFormModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            street: faker.Address.StreetAddress(),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            postalCode: faker.Address.ZipCode("#####")))];
    }

    public static IReadOnlyCollection<AddressFormModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
