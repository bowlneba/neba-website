using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Tournaments.RemoveTournamentSponsor;

internal sealed class RemoveTournamentSponsorRequestValidator
    : Validator<RemoveTournamentSponsorRequest>
{
    public RemoveTournamentSponsorRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .NotEmpty().WithErrorCode("RemoveTournamentSponsorRequest.TournamentIdRequired").WithMessage("Tournament ID is required.")
            .MustParseAsUlid().WithErrorCode("RemoveTournamentSponsorRequest.TournamentIdInvalidLength").WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.SponsorId)
            .NotEmpty().WithErrorCode("RemoveTournamentSponsorRequest.SponsorIdRequired").WithMessage("Sponsor ID is required.")
            .MustParseAsUlid().WithErrorCode("RemoveTournamentSponsorRequest.SponsorIdInvalidLength").WithMessage("Sponsor ID must be a 26-character ULID.");
    }
}