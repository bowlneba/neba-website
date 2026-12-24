using FastEndpoints;
using FluentValidation;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed class ListRegisteredBowlersRequestValidator
    : Validator<ListRegisteredBowlersRequest>
{
    public ListRegisteredBowlersRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "ListRegisteredBowlersRequest.TournamentId");
    }
}
