using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

internal static class PointsListOverrideDtoFactory
{
    public static PointsListOverrideDto Create(
        PointsListOverrideId? overrideId = null,
        BowlerId? bowlerId = null,
        string? kind = null,
        int? points = null)
        => new(
            overrideId ?? new PointsListOverrideId("01JBQ5Y7K3M9N2P4R6T8V0W6E1"),
            bowlerId ?? new BowlerId("01JBQ5Y7K3M9N2P4R6T8V0W2A2"),
            "Pat Point",
            kind ?? "Add",
            points ?? 412,
            "From the printed point list.",
            "admin-1",
            new DateTimeOffset(2025, 7, 1, 12, 0, 0, TimeSpan.Zero),
            true);

    public static IReadOnlyList<PointsListOverrideDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            overrideId: new PointsListOverrideId(Ulid.BogusString(faker)),
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            kind: faker.PickRandom("Add", "Clear"),
            points: faker.Random.Int(1, 900)))];
    }
}