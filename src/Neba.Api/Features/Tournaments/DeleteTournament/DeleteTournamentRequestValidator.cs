using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Tournaments.DeleteTournament;

internal sealed class DeleteTournamentRequestValidator
    : Validator<DeleteTournamentRequest>
{
    public DeleteTournamentRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty()
            .WithErrorCode("DeleteTournamentRequest.IdRequired")
            .WithMessage("Id is required.")
            .MustParseAsUlid()
            .WithErrorCode("DeleteTournamentRequest.IdInvalidLength")
            .WithMessage("Id must be a 26-character ULID.");
    }
}