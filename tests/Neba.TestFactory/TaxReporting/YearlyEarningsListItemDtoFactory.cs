using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsListItemDtoFactory
{
    public const decimal ValidTournamentPrizeMoney = 1_500m;
    public const decimal ValidSeriesPayouts = 750m;
    public const bool ValidIsAtOrOverThreshold = true; // 2,250 against the 2026 threshold of 2,000
    public const bool ValidHasSsnOnFile = true;

    // leftOutReasons takes the domain type; the DTO carries each reason's Name.
    public static YearlyEarningsListItemDto Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        decimal? tournamentPrizeMoney = null,
        decimal? seriesPayouts = null,
        decimal? total = null,
        bool? isAtOrOverThreshold = null,
        bool? hasSsnOnFile = null,
        IReadOnlyCollection<LeftOutReason>? leftOutReasons = null,
        string? tinStatus = null,
        bool? differsFromSoftware = null,
        bool? isEighteenOrUnder = null)
    {
        var prizeMoney = tournamentPrizeMoney ?? ValidTournamentPrizeMoney;
        var payouts = seriesPayouts ?? ValidSeriesPayouts;

        return new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Total = total ?? prizeMoney + payouts,
            TournamentPrizeMoney = prizeMoney,
            SeriesPayouts = payouts,
            IsAtOrOverThreshold = isAtOrOverThreshold ?? ValidIsAtOrOverThreshold,
            HasSsnOnFile = hasSsnOnFile ?? ValidHasSsnOnFile,
            LeftOutReasons = [.. (leftOutReasons ?? []).Select(reason => reason.Name)],
            TinStatus = tinStatus ?? TinStatusValues.Unverified,
            DiffersFromSoftware = differsFromSoftware ?? false,
            IsEighteenOrUnder = isEighteenOrUnder ?? false
        };
    }

    // Correlation: Total = parts; IsAtOrOverThreshold follows Total against 2,000; highest total first.
    internal static IReadOnlyCollection<YearlyEarningsListItemDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        LeftOutReason[][] reasonSets = [[], [], [], [], [LeftOutReason.Deceased], [LeftOutReason.OutsideUnitedStates]];

        var rows = Enumerable.Range(0, count).Select(_ =>
        {
            var prizeMoney = Math.Round(faker.Random.Decimal(0, 4_000), 2);
            var payouts = faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Decimal(0, 2_000), 2) : 0m;

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
                tournamentPrizeMoney: prizeMoney,
                seriesPayouts: payouts,
                isAtOrOverThreshold: prizeMoney + payouts >= 2_000m,
                hasSsnOnFile: faker.Random.Bool(0.7f),
                leftOutReasons: faker.PickRandom(reasonSets));
        }).ToList();

        return [.. rows.OrderByDescending(row => row.Total)];
    }

    public static IReadOnlyCollection<YearlyEarningsListItemDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}