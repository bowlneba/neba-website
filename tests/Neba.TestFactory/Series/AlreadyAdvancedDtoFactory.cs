using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

internal static class AlreadyAdvancedDtoFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W3A2";
    public const string ValidBowlerName = "Kyle Wilks";
    public const int ValidPlace = 2;
    public const string ValidEarlierStageId = "01JBQ5Y7K3M9N2P4R6T8V0W1X4";
    public const int ValidEarlierStageOrder = 1;

    public static AlreadyAdvancedDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? place = null,
        SeriesStageId? earlierStageId = null,
        int? earlierStageOrder = null)
        => new(
            bowlerId ?? new BowlerId(ValidBowlerId),
            bowlerName ?? ValidBowlerName,
            place ?? ValidPlace,
            earlierStageId ?? new SeriesStageId(ValidEarlierStageId),
            earlierStageOrder ?? ValidEarlierStageOrder);

    public static IReadOnlyList<AlreadyAdvancedDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(new BowlerId(Ulid.BogusString(faker)), faker.Name.FullName(), index))];
    }
}