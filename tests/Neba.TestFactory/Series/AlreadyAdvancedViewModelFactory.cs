using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class AlreadyAdvancedViewModelFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W3A2";
    public const string ValidBowlerName = "Kyle Wilks";

    public static AlreadyAdvancedViewModel Create(
        string? bowlerId = null,
        string? bowlerName = null,
        int? place = null,
        int? earlierStageOrder = null)
        => new(bowlerId ?? ValidBowlerId, bowlerName ?? ValidBowlerName, place ?? 2, earlierStageOrder ?? 1);

    public static IReadOnlyList<AlreadyAdvancedViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), faker.Name.FullName(), index))];
    }
}