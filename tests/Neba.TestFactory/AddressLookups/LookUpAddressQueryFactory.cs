using Neba.Api.Contacts.Domain;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.AddressLookups;

internal static class LookUpAddressQueryFactory
{
    public static LookUpAddressQuery Create(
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
