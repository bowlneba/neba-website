using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>One save or make at a time for a tournament's lineage statement.</summary>
internal static class LineageLock
{
    public static string Key(TournamentId id) => $"lineage:{id}";
}
