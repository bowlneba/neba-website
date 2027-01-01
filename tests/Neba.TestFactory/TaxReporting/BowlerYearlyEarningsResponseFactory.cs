using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class BowlerYearlyEarningsResponseFactory
{
    public const string ValidBowlerName = YearlyEarningsListItemResponseFactory.ValidBowlerName;
    public const int ValidYear = TaxYearResponseFactory.ValidYear;

    public static BowlerYearlyEarningsResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? year = null,
        IReadOnlyCollection<TournamentEarningResponse>? tournamentEarnings = null,
        IReadOnlyCollection<SeriesPayoutEarningResponse>? seriesPayoutEarnings = null,
        bool? canTakeScholarship = null,
        IReadOnlyCollection<SidePrizeEarningResponse>? sidePrizeEarnings = null,
        IReadOnlyCollection<SideFundEarningResponse>? sideFundEarnings = null)
        => new()
        {
            BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Year = year ?? ValidYear,
            CanTakeScholarship = canTakeScholarship ?? false,
            TournamentEarnings = tournamentEarnings ?? [TournamentEarningResponseFactory.Create()],
            SeriesPayoutEarnings = seriesPayoutEarnings ?? [SeriesPayoutEarningResponseFactory.Create()],
            SidePrizeEarnings = sidePrizeEarnings ?? [],
            SideFundEarnings = sideFundEarnings ?? []
        };

    // Pattern B: each bowler's sources come from the shared faker. The child dates are all in 2026, the year here.
    internal static IReadOnlyCollection<BowlerYearlyEarningsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            tournamentEarnings: TournamentEarningResponseFactory.Bogus(faker.Random.Int(0, 5), faker),
            seriesPayoutEarnings: SeriesPayoutEarningResponseFactory.Bogus(faker.Random.Int(0, 2), faker)))];
    }

    public static IReadOnlyCollection<BowlerYearlyEarningsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}