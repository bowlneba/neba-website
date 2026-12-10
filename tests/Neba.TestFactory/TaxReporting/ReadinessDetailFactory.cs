using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessDetailFactory
{
    // Every property is optional. Callers fill the ones their check kind uses: a skipped row, a tournament date or a Series step.
    public static ReadinessDetail Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        PayoutStep? step = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        DateOnly? date = null,
        decimal? amount = null)
        => new()
        {
            LegacyBowlerId = legacyBowlerId,
            BowlerId = bowlerId,
            BowlerName = bowlerName,
            Step = step,
            Reason = reason,
            RowCount = rowCount,
            Date = date,
            Amount = amount
        };

    // Correlation: each row is a skipped row (legacy id, linked bowler or not, reason, count, Software amount) or a Series
    // step (step, date). An unmapped bowler has no website bowler; a duplicate has one and more than one row.
    internal static IReadOnlyCollection<ReadinessDetail> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var ids = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            if (faker.Random.Bool())
            {
                return Create(
                    step: faker.PickRandom(PayoutStep.Placement, PayoutStep.Finale),
                    date: faker.Date.BetweenDateOnly(new DateOnly(2026, 1, 3), new DateOnly(2026, 12, 31)));
            }

            var amount = Math.Round(faker.Random.Decimal(0, 2_000), 2);
            if (faker.Random.Bool())
            {
                return Create(legacyBowlerId: ids.GetNext(), reason: SkippedResultReason.UnmappedBowler, rowCount: 1, amount: amount);
            }

            var bowler = LinkedBowlerFactory.Bogus(1, faker).Single();
            return Create(legacyBowlerId: ids.GetNext(), bowlerId: bowler.BowlerId, bowlerName: bowler.ListName,
                reason: SkippedResultReason.DuplicateRows, rowCount: faker.Random.Int(2, 3), amount: amount);
        })];
    }

    public static IReadOnlyCollection<ReadinessDetail> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
