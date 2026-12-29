namespace Neba.Api.Legacy.Tournaments.Stats;

// Properties, not constructor parameters, so Dapper converts whatever integer width Round has.
internal sealed class LegacyMatchPlayStatsRow
{
    public int BowlerId { get; init; }
    public int TournamentId { get; init; }
    public int Round { get; init; }
    public int Score { get; init; }
    public int Games { get; init; }
    public int HighGame { get; init; }
    public bool Winner { get; init; }
}
