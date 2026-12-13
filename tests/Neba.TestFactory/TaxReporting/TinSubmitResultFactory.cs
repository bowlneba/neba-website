using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TinSubmitResultFactory
{
    public static TinSubmitResult Create(
        TinSubmitOutcome? outcome = null, string? submissionId = null, string? recordId = null,
        TinAnswer? answer = null, int? triesLeft = null)
    {
        var accepted = (outcome ?? TinSubmitOutcome.Accepted) == TinSubmitOutcome.Accepted;

        return new(
            outcome ?? TinSubmitOutcome.Accepted,
            submissionId ?? (accepted ? BowlerTaxProfileFactory.ValidSubmissionId : null),
            recordId ?? (accepted ? BowlerTaxProfileFactory.ValidRecordId : null),
            answer ?? TinAnswer.Pending,
            triesLeft);
    }

    public static IReadOnlyCollection<TinSubmitResult> Bogus(int count, int? seed = null) => Bogus(count, SeededFaker.Create(seed));

    internal static IReadOnlyCollection<TinSubmitResult> Bogus(int count, Faker faker)
        => [.. Enumerable.Range(0, count).Select(_ => Create(faker.PickRandom<TinSubmitOutcome>()))];
}
