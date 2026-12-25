using Neba.Api.Contracts.SideCuts.ListSideCuts;

namespace Neba.TestFactory.Tournaments;

public static class SideCutResponseFactory
{
    public const string ValidName = "Senior";
    public const string ValidColor = "#0000FF";
    public const int ValidDisplayOrder = 3;
    public const string ValidId = "01000000000000000000000001";

    public static SideCutResponse Create(
        string? id = null,
        string? name = null,
        string? color = null,
        int? displayOrder = null)
        => new()
        {
            Id = id ?? ValidId,
            Name = name ?? ValidName,
            Color = color ?? ValidColor,
            DisplayOrder = displayOrder ?? ValidDisplayOrder
        };

    public static IReadOnlyCollection<SideCutResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SideCutResponse
        {
            Id = Ulid.BogusString(faker),
            Name = faker.Lorem.Word(),
            Color = faker.Internet.Color(format: global::Bogus.DataSets.ColorFormat.Hex),
            DisplayOrder = faker.Random.Int(1, 20)
        })];
    }
}