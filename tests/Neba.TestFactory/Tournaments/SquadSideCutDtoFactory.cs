using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

internal static class SquadSideCutDtoFactory
{
    public const string ValidName = "Senior";
    public const string ValidColor = "#0000FF";
    public const int ValidPriority = 1;
    public const int ValidRatio = 7;
    public const int ValidDisplayOrder = 3;
    public const string ValidId = "01000000000000000000000001";

    public static SquadSideCutDto Create(
        SideCutId? sideCutId = null,
        string? name = null,
        string? color = null,
        int? priority = null,
        int? ratio = null,
        int? displayOrder = null)
        => new()
        {
            SideCutId = sideCutId ?? new SideCutId(ValidId),
            Name = name ?? ValidName,
            Color = color ?? ValidColor,
            Priority = priority ?? ValidPriority,
            Ratio = ratio ?? ValidRatio,
            DisplayOrder = displayOrder ?? ValidDisplayOrder
        };

    public static IReadOnlyCollection<SquadSideCutDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(i => new SquadSideCutDto
        {
            SideCutId = new SideCutId(Ulid.BogusString(faker)),
            Name = faker.Lorem.Word(),
            Color = faker.Internet.Color(format: global::Bogus.DataSets.ColorFormat.Hex),
            Priority = i + 1,
            Ratio = faker.Random.Int(4, 10),
            DisplayOrder = i + 1
        })];
    }
}