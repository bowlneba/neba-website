using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class PublicStageViewModelFactory
{
    public const string ValidStageId = "01JBQ5Y7K3M9N2P4R6T8V0W1X4";
    public const string ValidTournamentName = "Spring Open";

    /// <summary>A Qualifying Stage with no results yet.</summary>
    public static PublicStageViewModel Create(
        string? id = null,
        int? order = null,
        string? kind = null,
        string? tournamentName = null,
        StageAdvancersViewModel? results = null)
        => new(
            id ?? ValidStageId, order ?? 1, kind ?? "Qualifying", tournamentName ?? ValidTournamentName,
            "/tournaments/spring-open", "Jun 28, 2025", "Top 8", null, null, results);

    public static IReadOnlyList<PublicStageViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), index, tournamentName: faker.Company.CompanyName()))];
    }
}