using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessDetailDtoFactory
{
    // step and reason take the domain types; the DTO carries their string forms.
    public static ReadinessDetailDto Create(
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
            Step = step?.ToString(),
            Reason = reason?.Name,
            RowCount = rowCount,
            Date = date,
            Amount = amount
        };

    // Correlation: a skipped row (legacy id, linked bowler or not, reason, count, Software amount) or a Series step (step, date).
    internal static IReadOnlyCollection<ReadinessDetailDto> Bogus(int count, Faker faker)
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

            var reason = faker.PickRandom(SkippedResultReason.List.ToArray());
            var linked = reason != SkippedResultReason.UnmappedBowler;

            return Create(
                legacyBowlerId: ids.GetNext(),
                bowlerId: linked ? new BowlerId(Ulid.BogusString(faker)) : null,
                bowlerName: linked ? faker.Name.LastName() + ", " + faker.Name.FirstName() : null,
                reason: reason,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : 1,
                amount: Math.Round(faker.Random.Decimal(0, 2_000), 2));
        })];
    }

    public static IReadOnlyCollection<ReadinessDetailDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
