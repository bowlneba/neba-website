using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class PointsListOverrideFactory
{
    /// <summary>An Add for 412 points. It persists only through the Series and needs a stored bowler.</summary>
    public static PointsListOverride Create(
        OverrideKind? kind = null,
        BowlerId? bowlerId = null,
        int? points = null,
        string? reason = null,
        string? createdBy = null,
        DateTimeOffset? createdAt = null)
        => PointsListOverride.Create(
            kind ?? OverrideKind.Add, bowlerId ?? BowlerId.New(), points ?? 412, reason ?? "From the printed point list.",
            createdBy ?? "admin-1", createdAt ?? new DateTimeOffset(2025, 7, 1, 12, 0, 0, TimeSpan.Zero)).Value;

    public static IReadOnlyList<PointsListOverride> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            kind: faker.PickRandom(OverrideKind.Add, OverrideKind.Clear),
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            points: faker.Random.Int(1, 900),
            reason: faker.Lorem.Sentence()))];
    }
}