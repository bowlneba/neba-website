using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class PointsListViewModelFactory
{
    public const string ValidTournamentId = "01JBQ5Y7K3M9N2P4R6T8V0W5D2";
    public const string ValidTournamentName = "Points Open";
    public const string ValidStatus = "Pending";
    public static readonly DateOnly ValidEndDate = new(2025, 6, 28);

    /// <summary>A Pending list with no bowlers, picks or actions.</summary>
    internal static PointsListViewModel Create(
        string? status = null,
        IReadOnlyList<PointsListEntryViewModel>? entries = null,
        IReadOnlyList<StageOverrideViewModel>? overrides = null,
        int? vacancyCount = null,
        bool isStale = false,
        string? problem = null,
        bool canMakeOfficial = false,
        bool canChange = false,
        bool canRecompute = false)
        => new(
            ValidTournamentId,
            ValidTournamentName,
            ValidEndDate,
            status ?? ValidStatus,
            isStale,
            problem,
            vacancyCount,
            canMakeOfficial,
            entries ?? [],
            overrides ?? [],
            canChange,
            canRecompute);

    internal static IReadOnlyList<PointsListViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(0, count).Select(_ => Create(vacancyCount: faker.Random.Int(0, 20)))];
    }
}