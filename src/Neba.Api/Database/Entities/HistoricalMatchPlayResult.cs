using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Entities;

internal sealed class HistoricalMatchPlayResult
{
    public int TournamentId { get; init; }
    public Tournament Tournament { get; init; } = null!;
    public int BowlerId { get; init; }
    public Bowler Bowler { get; init; } = null!;
    public short Round { get; init; }
    public int? Score { get; init; }
    public int? Games { get; init; }
    public int? HighGame { get; init; }
    public bool Won { get; init; }
    public bool Forfeited { get; init; }
}
