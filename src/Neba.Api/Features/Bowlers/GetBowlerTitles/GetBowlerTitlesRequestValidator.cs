using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Bowlers.GetBowlerTitles;

internal sealed class GetBowlerTitlesRequestValidator : Validator<GetBowlerTitlesRequest>
{
    public GetBowlerTitlesRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .NotEmpty()
            .WithErrorCode("GetBowlerTitlesRequest.BowlerIdRequired")
            .WithMessage("Bowler ID is required.")
            .MustParseAsUlid()
            .WithErrorCode("GetBowlerTitlesRequest.BowlerIdInvalidLength")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}