using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;

namespace Neba.TestFactory.Stats;

internal static class SoftwareStatsFactory
{
    public static SoftwareStats Create(
        IReadOnlyCollection<QualifyingRow>? qualifying = null,
        IReadOnlyCollection<SoftwareMatchPlayRow>? matchPlay = null,
        IReadOnlyCollection<CreditRow>? credits = null,
        IReadOnlyCollection<CupResultRow>? cupResults = null,
        IReadOnlyDictionary<BowlerId, int>? unmappedBowlers = null)
        => new(
            qualifying ?? [],
            matchPlay ?? [],
            credits ?? [],
            cupResults ?? [],
            unmappedBowlers ?? new Dictionary<BowlerId, int>());

    public static IReadOnlyCollection<SoftwareStats> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            qualifying: QualifyingRowFactory.Bogus(2, seed + i)))];
}
