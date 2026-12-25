using Neba.Api.Contracts.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

public static class SquadSideCutResponseFactory
{
    public const string ValidId = "01000000000000000000000001";

    public static SquadSideCutResponse Create(
        string? sideCutId = null,
        string? name = null,
        string? color = null,
        int? priority = null,
        int? ratio = null,
        int? displayOrder = null)
        => new()
        {
            SideCutId = sideCutId ?? ValidId,
            Name = name ?? "Senior",
            Color = color ?? "#0000FF",
            Priority = priority ?? 1,
            Ratio = ratio ?? 7,
            DisplayOrder = displayOrder ?? 3
        };

    public static IReadOnlyCollection<SquadSideCutResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(i => new SquadSideCutResponse
        {
            SideCutId = Ulid.BogusString(faker),
            Name = faker.Lorem.Word(),
            Color = faker.Internet.Color(format: global::Bogus.DataSets.ColorFormat.Hex),
            Priority = i + 1,
            Ratio = faker.Random.Int(4, 10),
            DisplayOrder = i + 1
        })];
    }
}
