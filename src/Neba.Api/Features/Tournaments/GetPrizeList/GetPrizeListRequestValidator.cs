using FastEndpoints;

namespace Neba.Api.Features.Tournaments.GetPrizeList;

internal sealed class GetPrizeListRequestValidator : Validator<GetPrizeListRequest>
{
    public GetPrizeListRequestValidator()
        => RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "GetPrizeListRequest.TournamentId");
}
