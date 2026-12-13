using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.ReturnToSoftware;

internal sealed class ReturnToSoftwareRequestValidator
    : Validator<ReturnToSoftwareRequest>
{
    public ReturnToSoftwareRequestValidator()
    {
        RuleFor(r => r.BowlerId).IsTinBowlerId("ReturnToSoftwareRequest");

        RuleFor(r => r.NameOwner)
            .NotNull()
            .WithErrorCode("ReturnToSoftwareRequest.NameOwnerRequired")
            .WithMessage("NameOwner is required.");

        When(r => r.NameOwner is not null, () =>
        {
            RuleFor(r => r.NameOwner.Reason).IsTinReason("ReturnToSoftwareRequest");

            RuleFor(r => r.NameOwner.Owner)
                .Equal(NameOwnerValues.Software)
                .WithErrorCode("ReturnToSoftwareRequest.OwnerInvalid")
                .WithMessage("The owner must be Software.");
        });
    }
}
