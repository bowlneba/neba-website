using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class StreamTournamentChangesRequestValidator : Validator<StreamTournamentChangesRequest>
{
    public StreamTournamentChangesRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("StreamTournamentChangesRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("StreamTournamentChangesRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("StreamTournamentChangesRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");
    }
}