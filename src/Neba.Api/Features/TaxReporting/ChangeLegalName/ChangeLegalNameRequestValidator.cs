using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed class ChangeLegalNameRequestValidator
    : Validator<ChangeLegalNameRequest>
{
    public ChangeLegalNameRequestValidator()
    {
        RuleFor(r => r.BowlerId).IsTinBowlerId("ChangeLegalNameRequest");

        RuleFor(r => r.LegalName)
            .NotNull()
            .WithErrorCode("ChangeLegalNameRequest.LegalNameRequired")
            .WithMessage("LegalName is required.");

        When(r => r.LegalName is not null, () =>
        {
            RuleFor(r => r.LegalName.Reason).IsTinReason("ChangeLegalNameRequest");

            RuleFor(r => r.LegalName.FirstName)
                .NotEmpty()
                .WithErrorCode("ChangeLegalNameRequest.FirstNameRequired")
                .WithMessage("First name is required.")
                .MaximumLength(31)
                .WithErrorCode("ChangeLegalNameRequest.FirstNameTooLong")
                .WithMessage("First name must be 31 characters or fewer.");

            RuleFor(r => r.LegalName.MiddleName)
                .MaximumLength(31)
                .WithErrorCode("ChangeLegalNameRequest.MiddleNameTooLong")
                .WithMessage("Middle name must be 31 characters or fewer.");

            RuleFor(r => r.LegalName.LastName)
                .NotEmpty()
                .WithErrorCode("ChangeLegalNameRequest.LastNameRequired")
                .WithMessage("Last name is required.")
                .MaximumLength(63)
                .WithErrorCode("ChangeLegalNameRequest.LastNameTooLong")
                .WithMessage("Last name must be 63 characters or fewer.");

            RuleFor(r => r.LegalName.Nickname)
                .MaximumLength(31)
                .WithErrorCode("ChangeLegalNameRequest.NicknameTooLong")
                .WithMessage("Nickname must be 31 characters or fewer.");

            RuleFor(r => r.LegalName.Suffix)
                .Must(suffix => string.IsNullOrWhiteSpace(suffix) || NameSuffix.TryFromValue(suffix, out _))
                .WithErrorCode("ChangeLegalNameRequest.SuffixInvalid")
                .WithMessage("Suffix is not known.");
        });
    }
}