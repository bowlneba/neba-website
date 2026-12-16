using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearReadinessFactsFactory
{
    public const int ValidYear = 2026;
    public const bool ValidHasThreshold = true;

    // Default: a ready year, with one finished tournament and no Series or skipped rows.
    public static TaxYearReadinessFacts Create(
        int? year = null,
        bool? hasThreshold = null,
        IReadOnlyCollection<ReadinessTournamentFacts>? tournaments = null,
        IReadOnlyCollection<SeriesPayoutFacts>? series = null,
        IReadOnlyCollection<SkippedResultFacts>? skippedResults = null,
        IReadOnlyCollection<LinkedBowler>? unverifiedBowlers = null)
        => new()
        {
            Year = year ?? ValidYear,
            HasThreshold = hasThreshold ?? ValidHasThreshold,
            Tournaments = tournaments ?? [ReadinessTournamentFactsFactory.Create()],
            Series = series ?? [],
            SkippedResults = skippedResults ?? [],
            UnverifiedBowlers = unverifiedBowlers ?? []
        };

    // Pattern B: children from the shared faker. Skipped rows point at one of the year's tournaments.
    internal static IReadOnlyCollection<TaxYearReadinessFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var tournaments = ReadinessTournamentFactsFactory.Bogus(faker.Random.Int(1, 6), faker);
            var skippedFrom = faker.PickRandom(tournaments.ToArray());

            return Create(
                year: ValidYear + i,
                hasThreshold: faker.Random.Bool(0.8f),
                tournaments: tournaments,
                series: SeriesPayoutFactsFactory.Bogus(faker.Random.Int(0, 2), faker),
                skippedResults: [.. SkippedResultFactsFactory.Bogus(faker.Random.Int(0, 3), faker)
                    .Select(row => row with { TournamentId = skippedFrom.Id, TournamentName = skippedFrom.Name })]);
        })];
    }

    public static IReadOnlyCollection<TaxYearReadinessFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}