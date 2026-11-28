using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class SeriesStandingViewModelFactory
{
    public const string ValidBowlerName = "Dave Smith";
    public const decimal ValidAmount = 500.00m;

    /// <summary>First place with 500.00, not a finalist.</summary>
    internal static SeriesStandingViewModel Create(
        string? bowlerId = null,
        string? bowlerName = null,
        int? position = 1,
        decimal? amount = ValidAmount,
        int? tournamentPlace = 1,
        bool? bowled = true,
        bool isFinalist = false)
        => new(bowlerId ?? Ulid.NewUlid().ToString(), bowlerName ?? ValidBowlerName, position, amount, tournamentPlace, bowled, isFinalist);

    internal static IReadOnlyList<SeriesStandingViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), faker.Name.FullName(), index, faker.Finance.Amount(0, 2000, 2), index))];
    }
}
