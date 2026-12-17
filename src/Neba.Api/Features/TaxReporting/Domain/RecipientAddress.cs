using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A United States mailing address exactly as sent on a return.</summary>
internal sealed record RecipientAddress
{
    public const int MaxStreetLength = 46;

    public const int MaxCityLength = 50;

    public const int MaxUnitLength = 46;

    public const int RegionLength = 2;

    public const int MaxPostalCodeLength = 10;

    private RecipientAddress()
    {
    }

    public string Street { get; private init; } = null!;

    public string? Unit { get; private init; }

    public string City { get; private init; } = null!;

    public string Region { get; private init; } = null!;

    public string PostalCode { get; private init; } = null!;

    public static ErrorOr<RecipientAddress> Create(Address? address)
    {
        if (address is null
            || address.Country != Country.UnitedStates
            || string.IsNullOrWhiteSpace(address.Street)
            || string.IsNullOrWhiteSpace(address.City)
            || address.Region.Length != RegionLength
            || string.IsNullOrWhiteSpace(address.PostalCode)
            || address.PostalCode.Length > MaxPostalCodeLength)
        {
            return TaxReturnErrors.AddressRequired;
        }

        var street = address.Street.Trim();
        var city = address.City.Trim();

        var unit = string.IsNullOrWhiteSpace(address.Unit) ? null : address.Unit.Trim();

        return street.Length > MaxStreetLength || city.Length > MaxCityLength || unit?.Length > MaxUnitLength
            ? TaxReturnErrors.AddressTooLong
            : new RecipientAddress
            {
                Street = street,
                Unit = unit,
                City = city,
                Region = address.Region,
                PostalCode = address.PostalCode,
            };
    }

    public override string ToString() => "[REDACTED]";
}