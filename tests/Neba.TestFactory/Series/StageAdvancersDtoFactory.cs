using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class StageAdvancersDtoFactory
{
    public const string ValidStageId = "01JBQ5Y7K3M9N2P4R6T8V0W1X4";
    public const int ValidOrder = 1;
    public const string ValidKind = "Qualifying";

    public static StageAdvancersDto Create(
        SeriesStageId? stageId = null,
        int? order = null,
        string? kind = null,
        IReadOnlyList<AdvancerDto>? advancers = null)
        => new(stageId ?? new SeriesStageId(ValidStageId), order ?? ValidOrder, kind ?? ValidKind, advancers ?? []);

    public static IReadOnlyList<StageAdvancersDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(new SeriesStageId(Ulid.BogusString(faker)), order: index))];
    }
}