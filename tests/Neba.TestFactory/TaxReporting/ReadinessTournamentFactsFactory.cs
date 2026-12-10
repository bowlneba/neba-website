using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessTournamentFactsFactory
{
    public const string ValidName = TournamentFactory.ValidName;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);
    public static readonly TournamentStatus ValidStatus = TournamentStatus.Completed;
    public const bool ValidResultsRecorded = true;

    // Default: finished with results recorded, so it raises no check.
    public static ReadinessTournamentFacts Create(
        TournamentId? id = null,
        string? name = null,
        DateOnly? endDate = null,
        TournamentStatus? status = null,
        bool? resultsRecorded = null)
        => new(
            id ?? TournamentId.New(),
            name ?? ValidName,
            endDate ?? ValidEndDate,
            status ?? ValidStatus,
            resultsRecorded ?? ValidResultsRecorded);

    // Correlation: only Completed/Truncated can have results recorded.
    internal static IReadOnlyCollection<ReadinessTournamentFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var status = faker.PickRandom(TournamentStatus.List.ToArray());

            return Create(
                id: new TournamentId(Ulid.BogusString(faker)),
                name: faker.Random.Words(2),
                endDate: faker.Date.BetweenDateOnly(new DateOnly(2026, 1, 3), new DateOnly(2026, 12, 31)),
                status: status,
                resultsRecorded: TournamentEarningsRules.Counts(status) && faker.Random.Bool(0.8f));
        })];
    }

    public static IReadOnlyCollection<ReadinessTournamentFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
