using Neba.Api.Contracts.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

public static class PointsListResponseFactory
{
    public const string ValidTournamentId = "01JBQ5Y7K3M9N2P4R6T8V0W5D2";
    public const string ValidTournamentName = "Points Open";
    public const string ValidStatus = "Computed";
    public static readonly DateOnly ValidEndDate = new(2025, 6, 28);

    /// <summary>A Computed list for one vacancy, with one bowler and no picks.</summary>
    public static PointsListResponse Create(
        string? status = null,
        IReadOnlyList<PointsListEntryResponse>? entries = null,
        IReadOnlyList<PointsListOverrideResponse>? overrides = null,
        bool isStale = false,
        string? problem = null,
        bool canMakeOfficial = false,
        int? vacancyCount = null)
        => new()
        {
            TournamentId = ValidTournamentId,
            TournamentName = ValidTournamentName,
            TournamentEndDate = ValidEndDate,
            IsChosenTournament = false,
            Status = status ?? ValidStatus,
            IsStale = isStale,
            Problem = problem,
            AsOf = ValidEndDate,
            VacancyCount = vacancyCount ?? 1,
            CanMakeOfficial = canMakeOfficial,
            Entries = entries ?? [PointsListEntryResponseFactory.Create()],
            Overrides = overrides ?? [],
        };

    public static IReadOnlyList<PointsListResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            status: faker.PickRandom("Pending", "Computed", "Official"),
            entries: PointsListEntryResponseFactory.Bogus(faker.Random.Int(1, 4), faker.Random.Int())))];
    }
}
