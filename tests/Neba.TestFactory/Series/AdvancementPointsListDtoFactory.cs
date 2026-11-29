using Neba.Api.Features.Series.GetSeriesAdvancement;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Series;

internal static class AdvancementPointsListDtoFactory
{
    public static AdvancementPointsListDto Create(
        TournamentId? tournamentId = null,
        string? status = null,
        IReadOnlyList<PointsListEntryDto>? entries = null,
        IReadOnlyList<PointsListOverrideDto>? overrides = null)
        => new()
        {
            TournamentId = tournamentId ?? new TournamentId("01JBQ5Y7K3M9N2P4R6T8V0W5D2"),
            TournamentName = "Points Open",
            TournamentEndDate = new DateOnly(2025, 6, 28),
            IsChosenTournament = false,
            Status = status ?? "Computed",
            IsStale = false,
            AsOf = new DateOnly(2025, 6, 28),
            VacancyCount = 1,
            CanMakeOfficial = false,
            Entries = entries ?? [PointsListEntryDtoFactory.Create()],
            Overrides = overrides ?? [],
        };

    public static IReadOnlyList<AdvancementPointsListDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            status: faker.PickRandom("Pending", "Computed", "Official"),
            entries: PointsListEntryDtoFactory.Bogus(2, faker.Random.Int())))];
    }
}