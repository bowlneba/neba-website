using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed class GetSquadScoresRequestValidator : Validator<GetSquadScoresRequest>
{
    public GetSquadScoresRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("GetSquadScoresRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("GetSquadScoresRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("GetSquadScoresRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.SquadId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("GetSquadScoresRequest.SquadIdRequired")
            .WithMessage("Squad ID is required.")
            .Length(26)
            .WithErrorCode("GetSquadScoresRequest.SquadIdInvalidLength")
            .WithMessage("Squad ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("GetSquadScoresRequest.SquadIdInvalidFormat")
            .WithMessage("Squad ID must be a 26-character ULID.");
    }
}
