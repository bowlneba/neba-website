using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>One save or make at a time for a tournament's prize list.</summary>
internal static class PrizeListLock
{
    public static string Key(TournamentId id) => $"prize-list:{id}";
}
