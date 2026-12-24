using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Fines.ListOutstandingFines;

internal sealed class ListOutstandingFinesRequestValidator
    : Validator<ListOutstandingFinesRequest>
{
    public ListOutstandingFinesRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "ListOutstandingFinesRequest.TournamentId");
    }
}