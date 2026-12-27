using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoreRowDtoFactory
{
    public const string ValidBowlerName = "Dave Smith";

    internal static SquadScoreRowDto Create(
        string? bowlerName = null,
        string? sideCutAbbreviation = null,
        string? sideCutName = null,
        string? sideCutColor = null,
        IReadOnlyList<int?>? games = null,
        int? total = null,
        bool? advances = null,
        SquadId? advancedInSquadId = null)
        => new()
        {
            BowlerName = bowlerName ?? ValidBowlerName,
            SideCutAbbreviation = sideCutAbbreviation,
            SideCutName = sideCutName,
            SideCutColor = sideCutColor,
            Games = games ?? [200, 210, 190, 220, 180],
            Total = total ?? games?.Sum(game => game ?? 0) ?? 1000,
            Advances = advances ?? false,
            AdvancedInSquadId = advancedInSquadId
        };

    internal static IReadOnlyCollection<SquadScoreRowDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadScoreRowDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerName: faker.Name.FullName(),
            games: [.. Enumerable.Range(0, 5).Select(_ => (int?)faker.Random.Int(100, 300))],
            advances: faker.Random.Bool()))];
    }
}