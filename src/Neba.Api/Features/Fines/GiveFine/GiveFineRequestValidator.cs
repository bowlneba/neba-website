using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Fines.GiveFine;

namespace Neba.Api.Features.Fines.GiveFine;

internal sealed class GiveFineRequestValidator
    : Validator<GiveFineRequest>
{
    public GiveFineRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "GiveFineRequest.TournamentId");

        RuleFor(r => r.BowlerId).IsUlid("Bowler", "GiveFineRequest.BowlerId");

        RuleFor(r => r.Fine)
            .NotNull().WithErrorCode("GiveFineRequest.FineRequired").WithMessage("Fine is required.")
            .SetValidator(new BowlerFineInputValidator());
    }
}