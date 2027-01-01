using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class BowlerYearlyEarningsDtoFactory
{
    public const int ValidYear = 2026;

    public static BowlerYearlyEarningsDto Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        int? year = null,
        IReadOnlyCollection<TournamentEarningDto>? tournaments = null,
        IReadOnlyCollection<SeriesPayoutEarningDto>? seriesPayouts = null,
        bool? canTakeScholarship = null,
        IReadOnlyCollection<SidePrizeEarningDto>? sidePrizes = null,
        IReadOnlyCollection<SideFundEarningDto>? sideFundEarnings = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Year = year ?? ValidYear,
            CanTakeScholarship = canTakeScholarship ?? false,
            Tournaments = tournaments ?? [TournamentEarningDtoFactory.Create()],
            SeriesPayouts = seriesPayouts ?? [SeriesPayoutEarningDtoFactory.Create()],
            SidePrizes = sidePrizes ?? [],
            SideFundEarnings = sideFundEarnings ?? []
        };

    // Pattern B: children from the shared faker.
    internal static IReadOnlyCollection<BowlerYearlyEarningsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            tournaments: TournamentEarningDtoFactory.Bogus(faker.Random.Int(0, 5), faker),
            seriesPayouts: SeriesPayoutEarningDtoFactory.Bogus(faker.Random.Int(0, 2), faker)))];
    }

    public static IReadOnlyCollection<BowlerYearlyEarningsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}