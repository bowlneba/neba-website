using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class SeriesChampionViewModelFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W4A1";
    public const string ValidBowlerName = "Dave Smith";

    /// <summary>Dave Smith.</summary>
    internal static SeriesChampionViewModel Create(
        string? bowlerId = null,
        string? bowlerName = null)
        => new(bowlerId ?? ValidBowlerId, bowlerName ?? ValidBowlerName);

    internal static IReadOnlyList<SeriesChampionViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), faker.Name.FullName()))];
    }
}
