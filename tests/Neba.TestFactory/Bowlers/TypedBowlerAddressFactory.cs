using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

internal static class TypedBowlerAddressFactory
{
    public static TypedBowlerAddress Create(
        string? street = null,
        string? city = null,
        string? region = null,
        Country? country = null,
        string? postalCode = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = country ?? Neba.Api.Contacts.Domain.Country.UnitedStates,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode
        };
}
