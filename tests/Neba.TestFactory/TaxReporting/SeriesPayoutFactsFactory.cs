using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

internal static class SeriesPayoutFactsFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public const bool ValidHasPlacementStage = true;
    public static readonly DateOnly ValidPlacementTournamentEndDate = new(2026, 10, 4);
    public const bool ValidPlacementTournamentCancelled = false;
    public const bool ValidPlacementOfficial = true;
    public const bool ValidPlacementStale = false;
    public const int ValidFinalistCount = 4;
    public const bool ValidFinaleOfficial = false;
    public static readonly IReadOnlyCollection<int> ValidPrizeFundPositions = [1, 2, 3, 4, 5, 6, 7, 8];

    // Default: an Official Placement Round and no Finale. hasPlacementStage: false clears the Placement fields.
    // A Finale date with no finalist count gets ValidFinalistCount (the two are set together).
    public static SeriesPayoutFacts Create(
        SeriesId? seriesId = null,
        string? seriesName = null,
        bool? hasPlacementStage = null,
        DateOnly? placementTournamentEndDate = null,
        bool? placementTournamentCancelled = null,
        bool? placementOfficial = null,
        bool? placementStale = null,
        int? finalistCount = null,
        DateOnly? finaleDate = null,
        bool? finaleOfficial = null,
        DateOnly? latestStageEndDate = null,
        IReadOnlyCollection<int>? prizeFundPositions = null)
    {
        var withPlacement = hasPlacementStage ?? ValidHasPlacementStage;
        var placementEnd = withPlacement ? placementTournamentEndDate ?? ValidPlacementTournamentEndDate : (DateOnly?)null;

        return new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            SeriesName = seriesName ?? ValidSeriesName,
            HasPlacementStage = withPlacement,
            PlacementTournamentEndDate = placementEnd,
            PlacementTournamentCancelled = withPlacement && (placementTournamentCancelled ?? ValidPlacementTournamentCancelled),
            PlacementOfficial = withPlacement && (placementOfficial ?? ValidPlacementOfficial),
            PlacementStale = withPlacement && (placementStale ?? ValidPlacementStale),
            FinalistCount = finalistCount ?? (finaleDate is null ? null : ValidFinalistCount),
            FinaleDate = finaleDate,
            FinaleOfficial = finaleDate is not null && (finaleOfficial ?? ValidFinaleOfficial),
            LatestStageEndDate = latestStageEndDate ?? placementEnd ?? ValidPlacementTournamentEndDate,
            PrizeFundPositions = prizeFundPositions ?? ValidPrizeFundPositions
        };
    }

    // Correlation: the Finale follows the Placement end date; FinaleOfficial only when the Placement Round is Official and
    // not stale (MakeFinaleOfficialBlocker); FinalistCount below the position count; stale only when Official.
    internal static IReadOnlyCollection<SeriesPayoutFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var placementEnd = faker.Date.BetweenDateOnly(new DateOnly(2026, 3, 1), new DateOnly(2026, 12, 20));
            var official = faker.Random.Bool(0.7f);
            var stale = official && faker.Random.Bool(0.2f);
            var positionCount = faker.Random.Int(4, 12);
            var hasFinale = faker.Random.Bool();

            return Create(
                seriesId: new SeriesId(Ulid.BogusString(faker)),
                seriesName: faker.Random.Words(3),
                placementTournamentEndDate: placementEnd,
                placementOfficial: official,
                placementStale: stale,
                finalistCount: hasFinale ? faker.Random.Int(2, positionCount - 1) : null,
                finaleDate: hasFinale ? placementEnd.AddDays(faker.Random.Int(7, 40)) : null,
                finaleOfficial: hasFinale && official && !stale && faker.Random.Bool(),
                latestStageEndDate: placementEnd,
                prizeFundPositions: [.. Enumerable.Range(1, positionCount)]);
        })];
    }

    public static IReadOnlyCollection<SeriesPayoutFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
