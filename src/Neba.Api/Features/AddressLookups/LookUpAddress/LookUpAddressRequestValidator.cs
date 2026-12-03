using FastEndpoints;

using FluentValidation;

using Neba.Api.Contacts;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

// No message may repeat a submitted value.
internal sealed class LookUpAddressRequestValidator
    : Validator<LookUpAddressRequest>
{
    public LookUpAddressRequestValidator()
    {
        RuleFor(r => r.Street)
            .NotEmpty()
            .WithErrorCode("LookUpAddressRequest.StreetRequired")
            .WithMessage("Street is required.")
            .MaximumLength(100)
            .WithErrorCode("LookUpAddressRequest.StreetTooLong")
            .WithMessage("Street must be 100 characters or fewer.");

        RuleFor(r => r.Unit)
            .MaximumLength(50)
            .WithErrorCode("LookUpAddressRequest.UnitTooLong")
            .WithMessage("Unit must be 50 characters or fewer.");

        RuleFor(r => r.City)
            .MaximumLength(50)
            .WithErrorCode("LookUpAddressRequest.CityTooLong")
            .WithMessage("City must be 50 characters or fewer.");

        RuleFor(r => r.City)
            .NotEmpty()
            .When(r => string.IsNullOrWhiteSpace(r.PostalCode))
            .WithErrorCode("LookUpAddressRequest.CityOrPostalCodeRequired")
            .WithMessage("Enter a city or a ZIP or postal code.");

        RuleFor(r => r.PostalCode)
            .MaximumLength(10)
            .WithErrorCode("LookUpAddressRequest.PostalCodeTooLong")
            .WithMessage("ZIP or postal code must be 10 characters or fewer.");

        RuleFor(r => r.Country)
            .Must(AddressRegions.IsCountry)
            .WithErrorCode("LookUpAddressRequest.CountryInvalid")
            .WithMessage("Country must be US or CA.");

        RuleFor(r => r.Region)
            .Must((request, region) => AddressRegions.IsRegionOf(request.Country, region))
            .WithErrorCode("LookUpAddressRequest.RegionInvalid")
            .WithMessage("State or province is not valid for the country.");
    }
}
