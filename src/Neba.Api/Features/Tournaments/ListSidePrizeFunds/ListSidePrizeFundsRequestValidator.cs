using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.ListSidePrizeFunds;

internal sealed class ListSidePrizeFundsRequestValidator : Validator<ListSidePrizeFundsRequest>
{
    public ListSidePrizeFundsRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "ListSidePrizeFundsRequest.TournamentId");
    }
}
