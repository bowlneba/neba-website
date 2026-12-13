using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TinStatusResultFactory
{
    public static TinStatusResult Create(TinLookupOutcome? outcome = null, TinAnswer? answer = null)
        => new(outcome ?? TinLookupOutcome.Found, answer ?? TinAnswer.Pending);

    public static IReadOnlyCollection<TinStatusResult> Bogus(int count, int? seed = null) => Bogus(count, SeededFaker.Create(seed));

    internal static IReadOnlyCollection<TinStatusResult> Bogus(int count, Faker faker)
        => [.. Enumerable.Range(0, count).Select(_ => Create(faker.PickRandom<TinLookupOutcome>(), faker.PickRandom<TinAnswer>()))];
}
