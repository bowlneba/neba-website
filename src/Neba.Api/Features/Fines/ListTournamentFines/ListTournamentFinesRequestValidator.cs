using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Fines.ListTournamentFines;

internal sealed class ListTournamentFinesRequestValidator
    : Validator<ListTournamentFinesRequest>
{
    public ListTournamentFinesRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "ListTournamentFinesRequest.TournamentId");
    }
}