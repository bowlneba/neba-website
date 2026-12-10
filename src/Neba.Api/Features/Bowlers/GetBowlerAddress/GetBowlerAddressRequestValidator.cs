using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressRequestValidator
    : Validator<GetBowlerAddressRequest>
{
    public GetBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("GetBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}