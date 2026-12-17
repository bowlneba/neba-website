using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsRowFactory
{
    public const bool ValidIsAtOrOverThreshold = true; // the default total, 2,250, against 2,000
    public const bool ValidHasSsnOnFile = true;

    public static YearlyEarningsRow Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        YearlyEarningsTotal? earnings = null,
        bool? isAtOrOverThreshold = null,
        bool? hasSsnOnFile = null,
        IReadOnlyCollection<LeftOutReason>? leftOutReasons = null,
        bool? isEighteenOrUnder = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Earnings = earnings ?? YearlyEarningsTotalFactory.Create(),
            IsAtOrOverThreshold = isAtOrOverThreshold ?? ValidIsAtOrOverThreshold,
            HasSsnOnFile = hasSsnOnFile ?? ValidHasSsnOnFile,
            IsEighteenOrUnder = isEighteenOrUnder ?? false,
            LeftOutReasons = leftOutReasons ?? []
        };

    // Correlation: IsAtOrOverThreshold follows Total against 2,000; highest total first.
    internal static IReadOnlyCollection<YearlyEarningsRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        LeftOutReason[][] reasonSets = [[], [], [], [], [LeftOutReason.Deceased], [LeftOutReason.OutsideUnitedStates]];

        var rows = Enumerable.Range(0, count).Select(_ =>
        {
            var earnings = YearlyEarningsTotalFactory.Bogus(1, faker).Single();

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
                earnings: earnings,
                isAtOrOverThreshold: earnings.Total >= 2_000m,
                hasSsnOnFile: faker.Random.Bool(0.7f),
                leftOutReasons: faker.PickRandom(reasonSets));
        }).ToList();

        return [.. rows.OrderByDescending(row => row.Earnings.Total)];
    }

    public static IReadOnlyCollection<YearlyEarningsRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}