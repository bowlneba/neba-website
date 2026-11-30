using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class AdvancerViewModelFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W3A1";
    public const string ValidBowlerName = "Dave Smith";

    public static AdvancerViewModel Create(
        string? bowlerId = null,
        string? bowlerName = null,
        int? place = null,
        int? blockTotal = null,
        bool advanced = true,
        int? alreadyAdvancedFromOrder = null)
        => new(bowlerId ?? ValidBowlerId, bowlerName ?? ValidBowlerName, place, blockTotal, advanced, alreadyAdvancedFromOrder);

    public static IReadOnlyList<AdvancerViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), faker.Name.FullName(), place: index))];
    }
}