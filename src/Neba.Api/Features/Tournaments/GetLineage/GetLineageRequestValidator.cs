using FastEndpoints;

namespace Neba.Api.Features.Tournaments.GetLineage;

internal sealed class GetLineageRequestValidator : Validator<GetLineageRequest>
{
    public GetLineageRequestValidator()
        => RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "GetLineageRequest.TournamentId");
}
