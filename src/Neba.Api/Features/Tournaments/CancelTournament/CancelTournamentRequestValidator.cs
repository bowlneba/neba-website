using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Tournaments.CancelTournament;

internal sealed class CancelTournamentRequestValidator
    : Validator<CancelTournamentRequest>
{
    public CancelTournamentRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty()
            .WithErrorCode("CancelTournamentRequest.IdRequired")
            .WithMessage("Id is required.")
            .MustParseAsUlid()
            .WithErrorCode("CancelTournamentRequest.IdInvalidLength")
            .WithMessage("Id must be a 26-character ULID.");
    }
}