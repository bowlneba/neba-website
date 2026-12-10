using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Website.Server.Series;

namespace Neba.TestFactory.TaxReporting;

/// <summary>
/// A detail has one of three shapes, set by its check's kind: a skipped result row, a tournament's end date, or a
/// Series step and date. <see cref="Create"/> sets any field; the shaped creators give each kind's usual detail.
/// </summary>
public static class ReadinessDetailResponseFactory
{
    public const int ValidLegacyBowlerId = 204_512;
    public const string ValidBowlerName = YearlyEarningsListItemResponseFactory.ValidBowlerName;
    public const string ValidStep = PayoutSteps.Placement;
    public const int ValidRowCount = 1;
    public const int ValidDuplicateRowCount = 2;
    public const decimal ValidAmount = 150m;
    public static readonly DateOnly ValidSeriesDate = new(2026, 10, 4);
    public static readonly DateOnly ValidTournamentEndDate = new(2026, 6, 7);
    public static readonly SkippedResultReason ValidReason = SkippedResultReason.UnmappedBowler;

    public static ReadinessDetailResponse Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? step = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        DateOnly? date = null,
        decimal? amount = null)
        => new()
        {
            LegacyBowlerId = legacyBowlerId,
            BowlerId = bowlerId?.Value.ToString(),
            BowlerName = bowlerName,
            Step = step,
            Reason = reason?.Name,
            RowCount = rowCount,
            Date = date,
            Amount = amount
        };

    /// <summary>
    /// A skipped row (skippedResultRows). An unmapped bowler has no website bowler, so no id or name; a duplicate
    /// has more than one row.
    /// </summary>
    public static ReadinessDetailResponse CreateSkippedRow(
        int? legacyBowlerId = null,
        SkippedResultReason? reason = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? rowCount = null,
        decimal? amount = null)
    {
        var resolvedReason = reason ?? ValidReason;
        var linked = resolvedReason != SkippedResultReason.UnmappedBowler;

        return Create(
            legacyBowlerId: legacyBowlerId ?? ValidLegacyBowlerId,
            bowlerId: bowlerId ?? (linked ? BowlerId.New() : (BowlerId?)null),
            bowlerName: bowlerName ?? (linked ? ValidBowlerName : null),
            reason: resolvedReason,
            rowCount: rowCount ?? (resolvedReason == SkippedResultReason.DuplicateRows ? ValidDuplicateRowCount : ValidRowCount),
            amount: amount ?? ValidAmount);
    }

    /// <summary>A tournament's end date (tournamentNotFinished, resultsNotRecorded).</summary>
    public static ReadinessDetailResponse CreateTournamentEndDate(DateOnly? date = null)
        => Create(date: date ?? ValidTournamentEndDate);

    /// <summary>
    /// A Series step and its date (seriesPayoutNotSettled, seriesPlacementStale). seriesWithoutPlacement carries the
    /// date only: pass <paramref name="noStep"/>.
    /// </summary>
    public static ReadinessDetailResponse CreateSeriesStep(string? step = null, DateOnly? date = null, bool? noStep = null)
        => Create(step: noStep == true ? null : step ?? ValidStep, date: date ?? ValidSeriesDate);

    // Correlation: skipped rows only, distinct legacy ids in ascending order (the API's order); a linked bowler has an
    // id and a name, an unmapped one has neither; duplicates have 2-3 rows.
    internal static IReadOnlyCollection<ReadinessDetailResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var ids = UniquePool.Create(Enumerable.Range(200_000, Math.Max(count, 1) * 4), faker.Random.Int());
        var legacyIds = ids.GetNext(count).Order().ToList();
        var reasons = SkippedResultReason.List.ToArray();

        return [.. legacyIds.Select(legacyId =>
        {
            var reason = faker.PickRandom(reasons);
            var linked = reason != SkippedResultReason.UnmappedBowler;

            return CreateSkippedRow(
                legacyBowlerId: legacyId,
                reason: reason,
                bowlerId: linked ? new BowlerId(Ulid.BogusString(faker)) : null,
                bowlerName: linked ? $"{faker.Name.LastName()}, {faker.Name.FirstName()}" : null,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : ValidRowCount,
                amount: Math.Round(faker.Random.Decimal(0, 2_000), 2));
        })];
    }

    public static IReadOnlyCollection<ReadinessDetailResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
