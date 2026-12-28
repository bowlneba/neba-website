using Bogus;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoreRowDtoFactory
{
    public const string ValidBowlerName = "Dave Smith";

    // The default games total 1000 over five games.
    public const int ValidOverUnder = 0;

    private static int? OverUnderFor(IReadOnlyList<int?> games)
        => games.Any(game => game is not null) ? games.Sum(game => game - 200 ?? 0) : null;

    internal static SquadScoreRowDto Create(
        string? bowlerName = null,
        string? sideCutAbbreviation = null,
        string? sideCutName = null,
        string? sideCutColor = null,
        IReadOnlyList<int?>? games = null,
        int? total = null,
        bool? advances = null,
        SquadId? advancedInSquadId = null,
        int? overUnder = null,
        IReadOnlyList<int>? highGames = null,
        IReadOnlyList<int>? bigBlockGames = null)
        => new()
        {
            BowlerName = bowlerName ?? ValidBowlerName,
            SideCutAbbreviation = sideCutAbbreviation,
            SideCutName = sideCutName,
            SideCutColor = sideCutColor,
            Games = games ?? [200, 210, 190, 220, 180],
            Total = total ?? games?.Sum(game => game ?? 0) ?? 1000,
            Advances = advances ?? false,
            AdvancedInSquadId = advancedInSquadId,
            OverUnder = overUnder ?? (games is null ? ValidOverUnder : OverUnderFor(games)),
            HighGames = highGames ?? [],
            BigBlockGames = bigBlockGames ?? []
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