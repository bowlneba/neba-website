using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressRequestValidator
    : Validator<SaveBowlingCenterAddressRequest>
{
    public SaveBowlingCenterAddressRequestValidator()
    {
        RuleFor(r => r.CertificationNumber)
            .NotEmpty()
            .WithErrorCode("SaveBowlingCenterAddressRequest.CertificationNumberRequired")
            .WithMessage("Certification number is required.")
            .MaximumLength(6)
            .WithErrorCode("SaveBowlingCenterAddressRequest.CertificationNumberTooLong")
            .WithMessage("Certification number must be 6 characters or fewer.");

        RuleFor(r => r.Address)
            .NotNull()
            .WithErrorCode("SaveBowlingCenterAddressRequest.AddressRequired")
            .WithMessage("Address is required.");

        When(r => r.Address is not null, () =>
        {
            RuleFor(r => r.Address.MatchToken)
                .NotEmpty()
                .WithErrorCode("SaveBowlingCenterAddressRequest.MatchTokenRequired")
                .WithMessage("A picked match is required.")
                .MaximumLength(4096)
                .WithErrorCode("SaveBowlingCenterAddressRequest.MatchTokenTooLong")
                .WithMessage("The match token is too long.");

            RuleFor(r => r.Address.Unit)
                .MaximumLength(50)
                .WithErrorCode("SaveBowlingCenterAddressRequest.UnitTooLong")
                .WithMessage("Unit must be 50 characters or fewer.");
        });
    }
}
