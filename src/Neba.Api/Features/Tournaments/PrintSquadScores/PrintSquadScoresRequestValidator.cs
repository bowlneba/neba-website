using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed class PrintSquadScoresRequestValidator : Validator<PrintSquadScoresRequest>
{
    public PrintSquadScoresRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("PrintSquadScoresRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("PrintSquadScoresRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("PrintSquadScoresRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.SquadId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("PrintSquadScoresRequest.SquadIdRequired")
            .WithMessage("Squad ID is required.")
            .Length(26)
            .WithErrorCode("PrintSquadScoresRequest.SquadIdInvalidLength")
            .WithMessage("Squad ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("PrintSquadScoresRequest.SquadIdInvalidFormat")
            .WithMessage("Squad ID must be a 26-character ULID.");
    }
}
