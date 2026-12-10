using FastEndpoints;

using FluentValidation;

using Neba.Api.Contacts;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

// No message may repeat a submitted value.
internal sealed class SaveBowlerAddressRequestValidator
    : Validator<SaveBowlerAddressRequest>
{
    public SaveBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("SaveBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");

        RuleFor(r => r.Address)
            .NotNull()
            .WithErrorCode("SaveBowlerAddressRequest.AddressRequired")
            .WithMessage("Address is required.");

        When(r => r.Address is not null, () =>
        {
            RuleFor(r => r.Address)
                .Must(input => string.IsNullOrWhiteSpace(input.MatchToken) != (input.Typed is null))
                .WithErrorCode("SaveBowlerAddressRequest.ExactlyOneAddress")
                .WithMessage("Send either a picked match or a typed address.");

            RuleFor(r => r.Address.CannotBeVerified)
                .Must((request, marked) => !marked || request.Address.Typed is not null)
                .WithErrorCode("SaveBowlerAddressRequest.CannotBeVerifiedNeedsTyped")
                .WithMessage("Only a typed address can be marked as one that cannot be verified.");

            RuleFor(r => r.Address.Unit)
                .MaximumLength(50)
                .WithErrorCode("SaveBowlerAddressRequest.UnitTooLong")
                .WithMessage("Unit must be 50 characters or fewer.");

            RuleFor(r => r.Address.MatchToken)
                .MaximumLength(4096)
                .WithErrorCode("SaveBowlerAddressRequest.MatchTokenTooLong")
                .WithMessage("The match token is too long.");
        });

        When(r => r.Address?.Typed is not null, () =>
        {
            RuleFor(r => r.Address.Typed!.Street)
                .NotEmpty()
                .WithErrorCode("SaveBowlerAddressRequest.StreetRequired")
                .WithMessage("Street is required.")
                .MaximumLength(100)
                .WithErrorCode("SaveBowlerAddressRequest.StreetTooLong")
                .WithMessage("Street must be 100 characters or fewer.");

            RuleFor(r => r.Address.Typed!.City)
                .NotEmpty()
                .WithErrorCode("SaveBowlerAddressRequest.CityRequired")
                .WithMessage("City is required.")
                .MaximumLength(50)
                .WithErrorCode("SaveBowlerAddressRequest.CityTooLong")
                .WithMessage("City must be 50 characters or fewer.");

            RuleFor(r => r.Address.Typed!.Country)
                .Must(AddressRegions.IsCountry)
                .WithErrorCode("SaveBowlerAddressRequest.CountryInvalid")
                .WithMessage("Country must be US or CA.");

            RuleFor(r => r.Address.Typed!.Region)
                .Must((request, region) => AddressRegions.IsRegionOf(request.Address.Typed!.Country, region))
                .WithErrorCode("SaveBowlerAddressRequest.RegionInvalid")
                .WithMessage("State or province is not valid for the country.");

            RuleFor(r => r.Address.Typed!.PostalCode)
                .NotEmpty()
                .WithErrorCode("SaveBowlerAddressRequest.PostalCodeRequired")
                .WithMessage("ZIP or postal code is required.")
                .MaximumLength(10)
                .WithErrorCode("SaveBowlerAddressRequest.PostalCodeTooLong")
                .WithMessage("ZIP or postal code must be 10 characters or fewer.");
        });
    }
}