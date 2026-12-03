using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Geography;

internal static class AddressSearchFactory
{
    public static AddressSearch Create(
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = country ?? Neba.Api.Contacts.Domain.Country.UnitedStates
        };
}
