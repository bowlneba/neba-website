using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreatePointsListOverride;

namespace Neba.TestFactory.Series;

public static class CreatePointsListOverrideInputFactory
{
    public static CreatePointsListOverrideInput Create(
        int? kind = null,
        string? bowlerId = null,
        int? points = null,
        string? reason = null,
        int? version = null)
        => new()
        {
            Kind = kind ?? OverrideKindValues.Add,
            BowlerId = bowlerId ?? Ulid.NewUlid().ToString(),
            Points = points ?? (kind is OverrideKindValues.Clear ? null : 412),
            Reason = reason ?? "From the printed point list.",
            Version = version ?? 3,
        };

    public static IReadOnlyList<CreatePointsListOverrideInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: Ulid.BogusString(faker),
            points: faker.Random.Int(1, 900),
            reason: faker.Lorem.Sentence(),
            version: faker.Random.Int(0, 50)))];
    }
}