using Bogus;

using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.TestFactory.Tournaments;

public static class ScoreRowViewModelFactory
{
    public const string ValidBowlerName = "Dave Smith";

    public static ScoreRowViewModel Create(
        string? bowlerName = null,
        SideCutBadge? badge = null,
        string? overUnder = null,
        IReadOnlyList<ScoreCellViewModel>? games = null,
        int? total = null,
        string? advancedOn = null,
        bool hasScores = true)
        => new()
        {
            BowlerName = bowlerName ?? ValidBowlerName,
            Badge = badge,
            OverUnder = overUnder ?? (hasScores ? "E" : string.Empty),
            OverUnderCss = "scores__plus",
            Games = games ?? [.. Enumerable.Range(0, 5).Select(_ => new ScoreCellViewModel(hasScores ? 200 : null, false, false, false))],
            Total = total ?? (hasScores ? 1000 : null),
            AdvancedOn = advancedOn
        };

    public static IReadOnlyList<ScoreRowViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyList<ScoreRowViewModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerName: faker.Name.FullName(),
            total: faker.Random.Int(800, 1300)))];
    }
}