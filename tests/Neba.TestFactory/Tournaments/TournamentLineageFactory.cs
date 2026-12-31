using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class TournamentLineageFactory
{
    public const decimal ValidRate = 3.50m;

    /// <summary>A new lineage with no rate.</summary>
    public static TournamentLineage Create(TournamentId? tournamentId = null)
        => TournamentLineage.Create(tournamentId ?? TournamentId.New());

    /// <summary>A lineage with a saved rate and donation.</summary>
    internal static TournamentLineage CreateWithAmounts(
        TournamentId? tournamentId = null,
        decimal? rate = ValidRate,
        decimal? donation = TournamentLineage.DefaultTrophyDonation,
        int? typedFinalsGames = null)
    {
        var lineage = Create(tournamentId);
        var set = lineage.SetAmounts(rate, donation, typedFinalsGames, canTypeFinalsGames: true);

        return set.IsError
            ? throw new InvalidOperationException($"Failed to set lineage amounts: {set.Errors[0].Description}")
            : lineage;
    }

    public static IReadOnlyCollection<TournamentLineage> Bogus(int count)
        => [.. Enumerable.Range(0, count).Select(_ => Create())];
}
