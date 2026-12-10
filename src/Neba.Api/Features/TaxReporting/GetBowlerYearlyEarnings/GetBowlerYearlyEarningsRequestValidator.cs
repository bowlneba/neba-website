using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

internal sealed class GetBowlerYearlyEarningsRequestValidator
    : Validator<GetBowlerYearlyEarningsRequest>
{
    public GetBowlerYearlyEarningsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetBowlerYearlyEarningsRequest");

        RuleFor(r => r.BowlerId)
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("GetBowlerYearlyEarningsRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}
