using Neba.Api.Contracts.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

public static class FieldEntryResponseFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W2A1";
    public const string ValidBowlerName = "Dave Smith";
    public const string ValidSourceStageId = "01JBQ5Y7K3M9N2P4R6T8V0W1X5";
    public const int ValidPlace = 1;
    public const bool ValidViaOverride = false;

    /// <summary>A bowler who qualified in first place.</summary>
    public static FieldEntryResponse Create(
        string? bowlerId = null,
        string? bowlerName = null,
        string? sourceStageId = null,
        int? place = null,
        bool? viaOverride = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = bowlerName ?? ValidBowlerName,
            SourceStageId = sourceStageId ?? ValidSourceStageId,
            Place = place ?? ValidPlace,
            ViaOverride = viaOverride ?? ValidViaOverride,
        };

    internal static IReadOnlyList<FieldEntryResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: Ulid.BogusString(faker),
            bowlerName: faker.Name.FullName(),
            sourceStageId: Ulid.BogusString(faker),
            place: faker.Random.Int(1, 40),
            viaOverride: faker.Random.Bool()))];
    }

    public static IReadOnlyList<FieldEntryResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}