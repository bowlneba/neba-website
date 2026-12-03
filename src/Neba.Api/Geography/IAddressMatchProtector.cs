using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Geography;

/// <summary>Issues and reads the short-lived token that carries a pickable match back to the API.</summary>
internal interface IAddressMatchProtector
{
    /// <summary>Protects a matched address, which must have coordinates. The unit is not carried.</summary>
    string Protect(Address address);

    /// <summary>Returns the address, or <see cref="AddressErrors.MatchNotValid"/> for a bad or expired token.</summary>
    ErrorOr<Address> Unprotect(string token);
}
