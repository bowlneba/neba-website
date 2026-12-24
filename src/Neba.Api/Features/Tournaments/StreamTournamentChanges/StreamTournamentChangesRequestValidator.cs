using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class StreamTournamentChangesRequestValidator : Validator<StreamTournamentChangesRequest>
{
    public StreamTournamentChangesRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .NotEmpty()
            .WithErrorCode("StreamTournamentChangesRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("StreamTournamentChangesRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.");
    }
}
