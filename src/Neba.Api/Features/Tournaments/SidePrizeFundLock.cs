using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>One change at a time to a tournament's side prize funds.</summary>
internal static class SidePrizeFundLock
{
    public static string Key(TournamentId id) => $"side-prize-funds:{id}";
}
