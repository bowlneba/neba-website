using Bogus;

using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.TestFactory.Tournaments;

public static class SquadSheetViewModelFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y";
    public const string ValidLabel = "Sat 9 AM";

    public static SquadSheetViewModel Create(
        string? id = null,
        string? label = null,
        SquadSummaryViewModel? summary = null,
        int? cutScore = null,
        int? gameCount = null,
        IReadOnlyList<ScoreRowViewModel>? finished = null,
        IReadOnlyList<ScoreRowViewModel>? didNotFinish = null,
        int? cutAfter = null,
        bool isPartlyImported = false)
        => new()
        {
            Id = id ?? ValidId,
            Label = label ?? ValidLabel,
            Summary = summary ?? SquadSummaryViewModelFactory.Create(),
            CutScore = cutScore,
            GameCount = gameCount ?? 5,
            Finished = finished ?? [ScoreRowViewModelFactory.Create()],
            DidNotFinish = didNotFinish ?? [],
            CutAfter = cutAfter ?? -1,
            IsPartlyImported = isPartlyImported
        };

    public static IReadOnlyList<SquadSheetViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyList<SquadSheetViewModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            id: Ulid.BogusString(faker),
            label: "Squad " + (i + 1),
            finished: ScoreRowViewModelFactory.Bogus(3, faker)))];
    }
}