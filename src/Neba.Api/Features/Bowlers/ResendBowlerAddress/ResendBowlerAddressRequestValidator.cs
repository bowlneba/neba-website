using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressRequestValidator
    : Validator<ResendBowlerAddressRequest>
{
    public ResendBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(id => id is { Length: 26 } && Ulid.TryParse(id, out _))
            .WithErrorCode("ResendBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}
