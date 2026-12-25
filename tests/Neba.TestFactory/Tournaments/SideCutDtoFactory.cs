using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSideCuts;

namespace Neba.TestFactory.Tournaments;

internal static class SideCutDtoFactory
{
    public static SideCutDto Create(
        SideCutId? id = null,
        string? name = null,
        string? color = null,
        int? displayOrder = null)
        => new()
        {
            Id = id ?? new SideCutId("01000000000000000000000001"),
            Name = name ?? "Senior",
            Color = color ?? "#0000FF",
            DisplayOrder = displayOrder ?? 3
        };

    public static IReadOnlyCollection<SideCutDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SideCutDto
        {
            Id = new SideCutId(Ulid.BogusString(faker)),
            Name = faker.Lorem.Word(),
            Color = faker.Internet.Color(format: global::Bogus.DataSets.ColorFormat.Hex),
            DisplayOrder = faker.Random.Int(1, 20)
        })];
    }
}
