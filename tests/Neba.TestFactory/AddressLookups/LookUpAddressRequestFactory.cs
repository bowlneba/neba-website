using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.AddressLookups;

public static class LookUpAddressRequestFactory
{
    public static LookUpAddressRequest Create(
        string? street = null,
        string? unit = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value
        };
}
