using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressRequestValidator
    : Validator<GetBowlerAddressRequest>
{
    public GetBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(id => id is { Length: 26 } && Ulid.TryParse(id, out _))
            .WithErrorCode("GetBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}
