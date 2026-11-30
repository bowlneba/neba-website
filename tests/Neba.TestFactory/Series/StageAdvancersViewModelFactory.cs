using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class StageAdvancersViewModelFactory
{
    public const string ValidStageId = "01JBQ5Y7K3M9N2P4R6T8V0W1X4";
    public const int ValidOrder = 1;
    public const string ValidKind = "Qualifying";

    public static StageAdvancersViewModel Create(
        string? id = null,
        int? order = null,
        string? kind = null,
        IReadOnlyList<AdvancerViewModel>? advancers = null)
        => new(id ?? ValidStageId, order ?? ValidOrder, kind ?? ValidKind, advancers ?? []);

    public static IReadOnlyList<StageAdvancersViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), index))];
    }
}