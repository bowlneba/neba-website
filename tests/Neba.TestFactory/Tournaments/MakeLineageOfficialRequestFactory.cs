using Neba.Api.Contracts.Tournaments.Lineage;

namespace Neba.TestFactory.Tournaments;

public static class MakeLineageOfficialRequestFactory
{
    public static MakeLineageOfficialRequest Create(
        string? tournamentId = null, bool includeSquads = false, bool acceptsProjected = false)
        => new()
        {
            TournamentId = tournamentId ?? SetLineageAmountsRequestFactory.ValidTournamentId,
            IncludeSquads = includeSquads,
            AcceptsProjected = acceptsProjected
        };
}
