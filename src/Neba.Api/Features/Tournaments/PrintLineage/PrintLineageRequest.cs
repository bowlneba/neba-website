using FastEndpoints;

namespace Neba.Api.Features.Tournaments.PrintLineage;

internal sealed class PrintLineageRequest
{
    [BindFrom("tournamentId")]
    public required string TournamentId { get; set; }

    [BindFrom("includeSquads")]
    public bool? IncludeSquads { get; set; }
}
