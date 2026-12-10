using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The SeriesPayoutFacts columns for each Series, read in SQL. Both readers build on it, so they cannot drift.</summary>
internal sealed record SeriesDatingRow
{
    public required SeriesId SeriesId { get; init; }
    public required string SeriesName { get; init; }
    public required bool HasPlacementStage { get; init; }
    public required DateOnly? PlacementTournamentEndDate { get; init; }
    public required bool PlacementTournamentCancelled { get; init; }
    public required bool PlacementOfficial { get; init; }
    public required bool PlacementStale { get; init; }
    public required int? FinalistCount { get; init; }
    public required DateOnly? FinaleDate { get; init; }
    public required bool FinaleOfficial { get; init; }
    public required DateOnly? LatestStageEndDate { get; init; }
}

internal static class SeriesPayoutDating
{
    public static IQueryable<SeriesDatingRow> Rows(IQueryable<Series.Domain.Series> series, IQueryable<Tournament> tournaments)
        => series.Select(s => new SeriesDatingRow
        {
            SeriesId = s.Id,
            SeriesName = s.Name,
            HasPlacementStage = s.Stages.Any(stage => stage.Kind == StageKind.Placement),
            PlacementTournamentEndDate = tournaments
                .Where(t => s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.TournamentId == t.Id))
                .Max(t => (DateOnly?)t.EndDate),
            PlacementTournamentCancelled = tournaments
                .Any(t => t.Status == TournamentStatus.Cancelled
                    && s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.TournamentId == t.Id)),
            PlacementOfficial = s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.Status == StageStatus.Official),
            PlacementStale = s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.IsStale),
            // EF turns a navigation through the optional owned Finale into null-safe columns (TournamentSeriesReader).
            FinalistCount = (int?)s.Finale!.FinalistCount,
            FinaleDate = (DateOnly?)s.Finale.Date,
            FinaleOfficial = s.FinaleOfficialAt != null,
            LatestStageEndDate = tournaments
                .Where(t => s.Stages.Any(stage => stage.TournamentId == t.Id))
                .Max(t => (DateOnly?)t.EndDate),
        });

    public static SeriesPayoutFacts ToFacts(SeriesDatingRow row, IReadOnlyCollection<int> prizeFundPositions)
        => new()
        {
            SeriesId = row.SeriesId,
            SeriesName = row.SeriesName,
            HasPlacementStage = row.HasPlacementStage,
            PlacementTournamentEndDate = row.PlacementTournamentEndDate,
            PlacementTournamentCancelled = row.PlacementTournamentCancelled,
            PlacementOfficial = row.PlacementOfficial,
            PlacementStale = row.PlacementStale,
            FinalistCount = row.FinalistCount,
            FinaleDate = row.FinaleDate,
            FinaleOfficial = row.FinaleOfficial,
            LatestStageEndDate = row.LatestStageEndDate,
            PrizeFundPositions = prizeFundPositions,
        };
}
