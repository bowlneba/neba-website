using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>
/// One lock per tournament, held by every write of its oil pattern, so that of two saves at once the last one wins.
/// Load the tournament only after taking it.
/// </summary>
internal static class OilPatternLock
{
    public static readonly TimeSpan RequestWait = TimeSpan.FromSeconds(10);

    public static string Key(TournamentId tournamentId) => $"tournament-oil-pattern:{tournamentId}";
}
