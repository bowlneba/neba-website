using Neba.Api.Contracts.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

public static class SquadSideCutResponseFactory
{
    public const string ValidName = "Senior";
    public const string ValidColor = "#0000FF";
    public const int ValidPriority = 1;
    public const int ValidRatio = 7;
    public const int ValidDisplayOrder = 3;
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
            Name = name ?? ValidName,
            Color = color ?? ValidColor,
            Priority = priority ?? ValidPriority,
            Ratio = ratio ?? ValidRatio,
            DisplayOrder = displayOrder ?? ValidDisplayOrder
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