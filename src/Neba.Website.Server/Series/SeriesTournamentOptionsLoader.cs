using ErrorOr;

using Neba.Api.Contracts.Seasons;
using Neba.Api.Contracts.Series;

using Neba.Website.Server.Services;

namespace Neba.Website.Server.Series;

internal sealed class SeriesTournamentOptionsLoader(ApiExecutor apiExecutor, ISeasonsApi seasonsApi, ISeriesApi seriesApi)
{
    /// <summary>
    /// The season's tournaments, minus any held by another Series and cancelled ones, sorted by start date.
    /// Also returns how many were left out, for the grid's note.
    /// </summary>
    public async Task<ErrorOr<SeriesTournamentOptions>> LoadAsync(
        string seasonId, string? editingSeriesId, CancellationToken ct = default)
    {
        var tournaments = await apiExecutor.ExecuteAsync("SeasonsApi", "ListTournamentsInSeason",
            token => seasonsApi.ListTournamentsInSeasonAsync(seasonId, token), ct);
        if (tournaments.IsError)
        {
            return tournaments.Errors;
        }

        var allSeries = await apiExecutor.ExecuteAsync("SeriesApi", "ListSeries",
            token => seriesApi.ListSeriesAsync(token), ct);
        if (allSeries.IsError)
        {
            return allSeries.Errors;
        }

        var held = allSeries.Value.Items
            .Where(s => s.SeasonId == seasonId && s.Id != editingSeriesId)
            .SelectMany(s => s.StageTournamentIds)
            .ToHashSet(StringComparer.Ordinal);

        var ordered = tournaments.Value.Items.OrderBy(t => t.StartDate).ToList();

        IReadOnlyList<SeriesTournamentOption> options = [.. ordered
            .Where(t => t.Status != "Cancelled" && !held.Contains(t.Id))
            .Select(ToOption)];

        // A points tournament may belong to another Series; it only has to count toward stats.
        IReadOnlyList<SeriesTournamentOption> statsEligible = [.. ordered
            .Where(t => t.Status != "Cancelled" && t.StatsEligible)
            .Select(ToOption)];

        return new SeriesTournamentOptions(options, held.Count, statsEligible);
    }

    private static SeriesTournamentOption ToOption(Neba.Api.Contracts.Seasons.ListTournamentsInSeason.SeasonTournamentResponse t)
        => new(t.Id, SeriesDisplay.TournamentOption(t.StartDate, t.Name), t.StartDate, t.EndDate, t.TeamSize);
}