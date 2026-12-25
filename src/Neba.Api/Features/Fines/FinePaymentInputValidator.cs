using FluentValidation;

using Neba.Api.Contracts.Fines;

namespace Neba.Api.Features.Fines;

internal sealed class FinePaymentInputValidator
    : AbstractValidator<FinePaymentInput>
{
    public FinePaymentInputValidator()
    {
        RuleFor(input => input.TournamentId).IsUlidWhenGiven("Tournament ID", "FinePaymentInput.TournamentId");

        RuleFor(input => input.SquadId).IsUlidWhenGiven("Squad ID", "FinePaymentInput.SquadId");

        RuleFor(input => input.PaidOn)
            .NotEmpty().WithErrorCode("FinePaymentInput.PaidOnRequired").WithMessage("The date paid is required.");
    }
}