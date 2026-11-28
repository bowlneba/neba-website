using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

internal static class FieldEntryDtoFactory
{
    public const string ValidBowlerName = "Dave Smith";
    public const int ValidPlace = 1;
    public const bool ValidViaOverride = false;

    /// <summary>A bowler who qualified in first place.</summary>
    public static FieldEntryDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        SeriesStageId? sourceStageId = null,
        int? place = null,
        bool? viaOverride = null)
        => new(
            bowlerId ?? BowlerId.New(),
            bowlerName ?? ValidBowlerName,
            sourceStageId ?? SeriesStageId.New(),
            place ?? ValidPlace,
            viaOverride ?? ValidViaOverride);

    internal static IReadOnlyList<FieldEntryDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: faker.Name.FullName(),
            sourceStageId: new SeriesStageId(Ulid.BogusString(faker)),
            place: faker.Random.Int(1, 40),
            viaOverride: faker.Random.Bool()))];
    }

    public static IReadOnlyList<FieldEntryDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}