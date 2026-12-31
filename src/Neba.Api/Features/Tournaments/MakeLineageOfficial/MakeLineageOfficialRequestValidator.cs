using FastEndpoints;

using Neba.Api.Contracts.Tournaments.Lineage;

namespace Neba.Api.Features.Tournaments.MakeLineageOfficial;

internal sealed class MakeLineageOfficialRequestValidator : Validator<MakeLineageOfficialRequest>
{
    public MakeLineageOfficialRequestValidator()
        => RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "MakeLineageOfficialRequest.TournamentId");
}
