using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

internal sealed class ListTournamentArtifactsRequestValidator
    : Validator<ListTournamentArtifactsRequest>
{
    public ListTournamentArtifactsRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "ListTournamentArtifactsRequest.TournamentId");
    }
}
