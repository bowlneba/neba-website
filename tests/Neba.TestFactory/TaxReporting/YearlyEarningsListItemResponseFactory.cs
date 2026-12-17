using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class YearlyEarningsListItemResponseFactory
{
    public const string ValidBowlerName = "Doe, John";
    public const decimal ValidTournamentPrizeMoney = 1_500m;
    public const decimal ValidSeriesPayouts = 750m;
    public const bool ValidHasSsnOnFile = true;

    // Total defaults to the sum of the parts; IsAtOrOverThreshold defaults to Total against the 2026 threshold
    // (2,250 >= 2,000), as the API sets it whether or not the bowler is left out.
    public static YearlyEarningsListItemResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        decimal? tournamentPrizeMoney = null,
        decimal? seriesPayouts = null,
        decimal? total = null,
        bool? isAtOrOverThreshold = null,
        bool? hasSsnOnFile = null,
        IReadOnlyCollection<string>? leftOutReasons = null,
        string? tinStatus = null,
        bool? differsFromSoftware = null,
        bool? isEighteenOrUnder = null)
    {
        var id = bowlerId ?? BowlerId.New();
        var prizeMoney = tournamentPrizeMoney ?? ValidTournamentPrizeMoney;
        var payouts = seriesPayouts ?? ValidSeriesPayouts;
        var resolvedTotal = total ?? prizeMoney + payouts;

        return new()
        {
            BowlerId = id.Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Total = resolvedTotal,
            TournamentPrizeMoney = prizeMoney,
            SeriesPayouts = payouts,
            IsAtOrOverThreshold = isAtOrOverThreshold ?? resolvedTotal >= TaxYearResponseFactory.ValidThresholdAmount,
            HasSsnOnFile = hasSsnOnFile ?? ValidHasSsnOnFile,
            LeftOutReasons = leftOutReasons ?? [],
            TinStatus = tinStatus ?? TinStatusValues.Unverified,
            DiffersFromSoftware = differsFromSoftware ?? false,
            IsEighteenOrUnder = isEighteenOrUnder ?? false
        };
    }

    // Correlation: Total = prize money + payouts; IsAtOrOverThreshold follows Total against 2,000; highest total first;
    // LeftOutReasons from LeftOutReasonValues, empty for most rows.
    internal static IReadOnlyCollection<YearlyEarningsListItemResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        string[][] reasonSets =
        [
            [], [], [], [], [],
            [LeftOutReasonValues.Deceased],
            [LeftOutReasonValues.OutsideUnitedStates],
            [LeftOutReasonValues.Deceased, LeftOutReasonValues.OutsideUnitedStates],
        ];

        var rows = Enumerable.Range(0, count).Select(_ =>
        {
            var prizeMoney = Math.Round(faker.Random.Decimal(0, 4_000), 2);
            var payouts = faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Decimal(0, 2_000), 2) : 0m;

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
                tournamentPrizeMoney: prizeMoney,
                seriesPayouts: payouts,
                hasSsnOnFile: faker.Random.Bool(0.7f),
                leftOutReasons: faker.PickRandom(reasonSets));
        }).ToList();

        return [.. rows.OrderByDescending(row => row.Total)];
    }

    public static IReadOnlyCollection<YearlyEarningsListItemResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}