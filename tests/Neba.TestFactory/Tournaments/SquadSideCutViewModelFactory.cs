using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class SquadSideCutViewModelFactory
{
    public const string ValidName = "Senior";
    public const string ValidColor = "#FBF592";
    public const int ValidPriority = 1;
    public const int ValidDisplayOrder = 3;

    public static SquadSideCutViewModel Create(
        string? name = null,
        string? color = null,
        int? priority = null,
        int? displayOrder = null)
        => new()
        {
            Name = name ?? ValidName,
            Color = color ?? ValidColor,
            Priority = priority ?? ValidPriority,
            DisplayOrder = displayOrder ?? ValidDisplayOrder
        };

    public static IReadOnlyList<SquadSideCutViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Bogus.Faker();
        if (seed.HasValue) faker.Random = new Bogus.Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            name: faker.Random.AlphaNumeric(8),
            color: faker.Internet.Color(),
            priority: i + 1,
            displayOrder: i + 1))];
    }
}
