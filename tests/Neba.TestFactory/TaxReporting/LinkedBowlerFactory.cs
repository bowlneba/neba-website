using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class LinkedBowlerFactory
{
    public static readonly string ValidListName = NameFactory.Create().ToListName();

    public static LinkedBowler Create(BowlerId? bowlerId = null, string? listName = null)
        => new(bowlerId ?? BowlerId.New(), listName ?? ValidListName);

    internal static IReadOnlyCollection<LinkedBowler> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()).ToListName()))];
    }

    public static IReadOnlyCollection<LinkedBowler> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
