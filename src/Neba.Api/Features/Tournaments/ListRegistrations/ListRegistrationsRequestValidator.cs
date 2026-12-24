using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed class ListRegistrationsRequestValidator : Validator<ListRegistrationsRequest>
{
    public ListRegistrationsRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("ListRegistrationsRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("ListRegistrationsRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("ListRegistrationsRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.SquadId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("ListRegistrationsRequest.SquadIdRequired")
            .WithMessage("Squad ID is required.")
            .Length(26)
            .WithErrorCode("ListRegistrationsRequest.SquadIdInvalidLength")
            .WithMessage("Squad ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("ListRegistrationsRequest.SquadIdInvalidFormat")
            .WithMessage("Squad ID must be a 26-character ULID.");
    }
}
