using FastEndpoints;

using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.Api.Features.Tournaments.MakePrizeList;

internal sealed class MakePrizeListRequestValidator : Validator<MakePrizeListRequest>
{
    public MakePrizeListRequestValidator()
        => RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "MakePrizeListRequest.TournamentId");
}
