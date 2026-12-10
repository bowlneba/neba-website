using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressRequestValidator
    : Validator<ResendBowlerAddressRequest>
{
    public ResendBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("ResendBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}