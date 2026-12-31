using FastEndpoints;

namespace Neba.Api.Features.Tournaments.PrintLineage;

internal sealed class PrintLineageRequestValidator : Validator<PrintLineageRequest>
{
    public PrintLineageRequestValidator()
        => RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "PrintLineageRequest.TournamentId");
}
