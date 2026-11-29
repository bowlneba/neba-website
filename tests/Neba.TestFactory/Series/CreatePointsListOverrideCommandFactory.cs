using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.CreatePointsListOverride;
using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

internal static class CreatePointsListOverrideCommandFactory
{
    public static CreatePointsListOverrideCommand Create(
        SeriesId? seriesId = null,
        OverrideKind? kind = null,
        BowlerId? bowlerId = null,
        int? points = null,
        string? reason = null,
        Ulid? callerUserId = null,
        int? version = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Kind = kind ?? OverrideKind.Add,
            BowlerId = bowlerId ?? BowlerId.New(),
            Points = points ?? 412,
            Reason = reason ?? "From the printed point list.",
            CallerUserId = callerUserId ?? Ulid.NewUlid(),
            Version = version ?? 3,
        };

    public static IReadOnlyList<CreatePointsListOverrideCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            points: faker.Random.Int(1, 900),
            reason: faker.Lorem.Sentence(),
            callerUserId: Ulid.Parse(Ulid.BogusString(faker), System.Globalization.CultureInfo.InvariantCulture),
            version: faker.Random.Int(0, 50)))];
    }
}