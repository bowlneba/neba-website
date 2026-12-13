using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TinLookupResultFactory
{
    public static TinLookupResult Create(TinLookupOutcome? outcome = null, TinAnswer? answer = null)
    {
        var found = (outcome ?? TinLookupOutcome.Found) == TinLookupOutcome.Found;

        return new(
            outcome ?? TinLookupOutcome.Found,
            found ? BowlerTaxProfileFactory.ValidSubmissionId : null,
            found ? BowlerTaxProfileFactory.ValidRecordId : null,
            answer ?? TinAnswer.Pending);
    }

    public static IReadOnlyCollection<TinLookupResult> Bogus(int count, int? seed = null) => Bogus(count, SeededFaker.Create(seed));

    internal static IReadOnlyCollection<TinLookupResult> Bogus(int count, Faker faker)
        => [.. Enumerable.Range(0, count).Select(_ => Create(faker.PickRandom<TinLookupOutcome>(), faker.PickRandom<TinAnswer>()))];
}
