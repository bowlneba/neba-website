using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class BowlerYearlyEarningsFactory
{
    public static BowlerYearlyEarnings Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        IReadOnlyCollection<TournamentEarningRow>? tournaments = null,
        IReadOnlyCollection<SeriesPayoutEarningRow>? seriesPayouts = null,
        bool? canTakeScholarship = null,
        IReadOnlyCollection<SidePrizeEarningRow>? sidePrizes = null,
        IReadOnlyCollection<SideFundEarningRow>? sideFunds = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            CanTakeScholarship = canTakeScholarship ?? false,
            Tournaments = tournaments ?? [TournamentEarningRowFactory.Create()],
            SeriesPayouts = seriesPayouts ?? [SeriesPayoutEarningRowFactory.Create()],
            SidePrizes = sidePrizes ?? [],
            SideFunds = sideFunds ?? []
        };

    // Pattern B: each bowler draws its own rows from the shared faker.
    internal static IReadOnlyCollection<BowlerYearlyEarnings> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            TournamentEarningRowFactory.Bogus(faker.Random.Int(0, 5), faker),
            SeriesPayoutEarningRowFactory.Bogus(faker.Random.Int(0, 2), faker)))];
    }

    public static IReadOnlyCollection<BowlerYearlyEarnings> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}