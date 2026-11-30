using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

internal static class PointsListEntryViewModelFactory
{
    public static PointsListEntryViewModel Create(
        string? bowlerId = null,
        string? bowlerName = null,
        int? points = null,
        bool? canClear = null)
        => new(bowlerId ?? "01JBQ5Y7K3M9N2P4R6T8V0W2A2", bowlerName ?? "Pat Point", points ?? 412, canClear ?? true);

    public static IReadOnlyList<PointsListEntryViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: Ulid.BogusString(faker),
            bowlerName: faker.Name.FullName(),
            points: faker.Random.Int(1, 900),
            canClear: faker.Random.Bool()))];
    }
}