using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Website.Server.Series;

namespace Neba.TestFactory.TaxReporting;

public static class ReadinessCheckResponseFactory
{
    public const string ValidKind = ReadinessCheckKindValues.ResultsNotRecorded;

    // A copy of ReadinessCheckKind's messages (internal to the API). The website shows Message as given, so the copy
    // only has to read like the API.
    private static readonly Dictionary<string, string> Messages = new(StringComparer.Ordinal)
    {
        [ReadinessCheckKindValues.NoThreshold] = "No threshold is set for this year.",
        [ReadinessCheckKindValues.TournamentNotFinished] = "This tournament is not finished.",
        [ReadinessCheckKindValues.ResultsNotRecorded] = "This tournament is finished, but its results are not recorded.",
        [ReadinessCheckKindValues.SeriesWithoutPlacement] =
            "This Series has no Placement Round, or its Placement tournament was cancelled, so its payout dates are unknown.",
        [ReadinessCheckKindValues.SeriesPayoutNotSettled] = "These Series payouts are not settled. The step named here is not Official.",
        [ReadinessCheckKindValues.SeriesPlacementStale] = "This Series' Placement Round is Official but marked stale. Review it.",
        [ReadinessCheckKindValues.SkippedResultRows] = "Some of this tournament's results could not be recorded on the website.",
    };

    // The API's order: checks sort by kind.
    private static readonly string[] KindOrder =
    [
        ReadinessCheckKindValues.NoThreshold,
        ReadinessCheckKindValues.TournamentNotFinished,
        ReadinessCheckKindValues.ResultsNotRecorded,
        ReadinessCheckKindValues.SeriesWithoutPlacement,
        ReadinessCheckKindValues.SeriesPayoutNotSettled,
        ReadinessCheckKindValues.SeriesPlacementStale,
        ReadinessCheckKindValues.SkippedResultRows,
    ];

    /// <summary>The message the API sends for <paramref name="kind"/>; the kind itself when unknown.</summary>
    public static string MessageFor(string kind)
        => Messages.GetValueOrDefault(kind, kind);

    /// <summary>Only a stale Placement Round is a warning; every other check blocks.</summary>
    public static string SeverityFor(string kind)
        => kind == ReadinessCheckKindValues.SeriesPlacementStale
            ? ReadinessSeverityValues.Warning
            : ReadinessSeverityValues.Blocking;

    // Severity and Message follow the kind unless passed. Subject and details default to none; pass them for a kind
    // that has them (see ReadinessDetailResponseFactory's shaped creators).
    public static ReadinessCheckResponse Create(
        string? kind = null,
        string? severity = null,
        string? message = null,
        string? subjectId = null,
        string? subjectName = null,
        IReadOnlyCollection<ReadinessDetailResponse>? details = null)
    {
        var resolvedKind = kind ?? ValidKind;

        return new()
        {
            Kind = resolvedKind,
            Severity = severity ?? SeverityFor(resolvedKind),
            Message = message ?? MessageFor(resolvedKind),
            SubjectId = subjectId,
            SubjectName = subjectName,
            Details = details ?? []
        };
    }

    // Correlation: sorted by kind as the API sends them. NoThreshold appears at most once and has no subject or
    // details. Tournament kinds carry the tournament and its end date; Series kinds carry the Series and a step
    // (none for seriesWithoutPlacement); skippedResultRows carries the tournament and 1-3 skipped rows.
    internal static IReadOnlyCollection<ReadinessCheckResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        string[] subjectKinds = [.. KindOrder.Skip(1)];

        var kinds = Enumerable.Range(0, count)
            .Select(i => i == 0 && faker.Random.Bool(0.2f) ? ReadinessCheckKindValues.NoThreshold : faker.PickRandom(subjectKinds))
            .OrderBy(kind => Array.IndexOf(KindOrder, kind))
            .ToList();

        return [.. kinds.Select(kind => kind switch
        {
            ReadinessCheckKindValues.NoThreshold => Create(kind: kind),
            ReadinessCheckKindValues.TournamentNotFinished or ReadinessCheckKindValues.ResultsNotRecorded => Create(
                kind: kind,
                subjectId: Ulid.BogusString(faker),
                subjectName: faker.Random.Words(2),
                details: [ReadinessDetailResponseFactory.CreateTournamentEndDate(
                    faker.Date.BetweenDateOnly(new DateOnly(2026, 1, 3), new DateOnly(2026, 12, 31)))]),
            ReadinessCheckKindValues.SkippedResultRows => Create(
                kind: kind,
                subjectId: Ulid.BogusString(faker),
                subjectName: faker.Random.Words(2),
                details: ReadinessDetailResponseFactory.Bogus(faker.Random.Int(1, 3), faker)),
            _ => Create(
                kind: kind,
                subjectId: Ulid.BogusString(faker),
                subjectName: faker.Random.Words(3),
                details: [ReadinessDetailResponseFactory.CreateSeriesStep(
                    step: kind == ReadinessCheckKindValues.SeriesPayoutNotSettled
                        ? faker.PickRandom(PayoutSteps.Placement, PayoutSteps.Finale)
                        : PayoutSteps.Placement,
                    date: faker.Date.BetweenDateOnly(new DateOnly(2026, 1, 3), new DateOnly(2026, 12, 31)),
                    noStep: kind == ReadinessCheckKindValues.SeriesWithoutPlacement)])
        })];
    }

    public static IReadOnlyCollection<ReadinessCheckResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
