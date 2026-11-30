using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;
using Neba.Api.Storage;

namespace Neba.Api.Features.Series.ListSeries;

internal sealed class ListSeriesQueryHandler(AppDbContext appDbContext, IFileStorageService fileStorageService, TimeProvider timeProvider)
    : IQueryHandler<ListSeriesQuery, IReadOnlyCollection<SeriesSummaryDto>>
{
    public async Task<IReadOnlyCollection<SeriesSummaryDto>> HandleAsync(ListSeriesQuery query, CancellationToken cancellationToken)
    {
        // Same cut-off as ListUpcomingTournaments: back up one day so a tournament ending today
        // still counts in every U.S. time zone.
        var cutoff = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);

        List<SeriesSummaryDto> summaries = await appDbContext.Series.AsNoTracking()
            .Join(appDbContext.Seasons.AsNoTracking(), series => series.SeasonId, season => season.Id,
                (series, season) => new { series, season })
            .OrderByDescending(x => x.season.StartDate)
            .ThenBy(x => x.series.Name)
            .Select(x => new SeriesSummaryDto
            {
                Id = x.series.Id,
                Name = x.series.Name,
                SeasonId = x.season.Id,
                SeasonDescription = x.season.Description,
                SeasonStartDate = x.season.StartDate,
                SeasonEndDate = x.season.EndDate,
                QualifyingStageCount = x.series.Stages.Count(s => s.Kind == StageKind.Qualifying),
                SurvivorStageCount = x.series.Stages.Count(s => s.Kind == StageKind.Survivor),
                PlacementStageCount = x.series.Stages.Count(s => s.Kind == StageKind.Placement),
                LogoContainer = x.series.Logo == null ? null : x.series.Logo.Container,
                LogoPath = x.series.Logo == null ? null : x.series.Logo.Path,
            })
            .ToListAsync(cancellationToken);

        // The URL is built here, the same way GetTournamentQueryHandler builds LogoUrl.
        summaries = [.. summaries.Select(s => s.LogoContainer is not null && s.LogoPath is not null
            ? s with { LogoUrl = fileStorageService.GetBlobUri(s.LogoContainer, s.LogoPath) }
            : s)];

        // Every Stage of every Series (a few dozen rows at most), in one query. It gives each Series' tournament
        // IDs, and the first Stage that has not ended.
        var stages = await appDbContext.Series.AsNoTracking()
            .SelectMany(series => series.Stages, (series, stage) => new { SeriesId = series.Id, stage.Order, stage.Kind, stage.TournamentId })
            .Join(appDbContext.Tournaments.AsNoTracking(), x => x.TournamentId, t => t.Id,
                (x, t) => new { x.SeriesId, x.Order, x.Kind, x.TournamentId, t.Name, t.StartDate, t.EndDate })
            .ToListAsync(cancellationToken);

        var stagesBySeries = stages.ToLookup(x => x.SeriesId);

        var nextBySeries = stages
            .Where(x => x.EndDate >= cutoff)
            .GroupBy(x => x.SeriesId)
            .ToDictionary(g => g.Key, g => g.MinBy(x => x.Order)!);

        var champions = await ChampionNamesAsync(cancellationToken);

        return [.. summaries.Select(summary =>
        {
            var withIds = summary with
            {
                ChampionName = champions.GetValueOrDefault(summary.Id),
                StageTournamentIds = [.. stagesBySeries[summary.Id].OrderBy(x => x.Order).Select(x => x.TournamentId)],
            };

            return nextBySeries.TryGetValue(summary.Id, out var next)
                ? withIds with
                {
                    NextStage = new SeriesNextStageDto
                    {
                        Kind = next.Kind.Name,
                        TournamentId = next.TournamentId,
                        TournamentName = next.Name,
                        TournamentStartDate = next.StartDate,
                        TournamentEndDate = next.EndDate,
                    },
                }
                : withIds;
        })];
    }

    // Far above the real count (at most two rows per Series). Newest Series come first if it is ever reached.
    private const int MaxChampionRows = 1000;

    // Only position 1 rows can be a Champion; the shared rule picks which of them is.
    private async Task<Dictionary<SeriesId, string>> ChampionNamesAsync(CancellationToken cancellationToken)
    {
        var leaders = await appDbContext.Series.AsNoTracking()
            .Where(series => series.Stages.Any(s => s.Kind == StageKind.Placement && s.Status == StageStatus.Official))
            .SelectMany(series => series.Positions, (series, position) => new
            {
                SeriesId = series.Id,
                HasFinale = series.Finale != null,
                FinaleOfficial = series.FinaleOfficialAt != null,
                position.Position,
                position.FinalePosition,
                position.Bowler.Name,
            })
            .Where(x => x.Position == 1 || x.FinalePosition == 1)
            .OrderByDescending(x => x.SeriesId)
            .Take(MaxChampionRows)
            .ToListAsync(cancellationToken);

        return leaders
            .Where(x => SeriesPayoutRules.IsChampion(
                x.Position, x.FinalePosition, x.HasFinale, placementOfficial: true, x.FinaleOfficial))
            .ToDictionary(x => x.SeriesId, x => x.Name.ToDisplayName());
    }
}