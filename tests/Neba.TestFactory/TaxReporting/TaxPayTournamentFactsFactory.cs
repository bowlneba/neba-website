using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayTournamentFactsFactory
{
    public const string ValidName = "Test Open";
    public const int ValidEntries = 40;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 14);

    // A completed singles tournament with scored entries: it counts and has no gap.
    public static TaxPayTournamentFacts Create(
        TournamentId? id = null,
        string? name = null,
        DateOnly? endDate = null,
        TournamentType? type = null,
        TournamentStatus? status = null,
        bool? resultsRecorded = null,
        int? entries = ValidEntries,
        TaxPayEntrySource? source = null)
    {
        var tournamentType = type ?? TournamentType.Singles;

        return new TaxPayTournamentFacts(
            id ?? TournamentId.New(),
            name ?? ValidName,
            endDate ?? ValidEndDate,
            tournamentType,
            status ?? TournamentStatus.Completed,
            resultsRecorded ?? true,
            entries,
            source ?? (tournamentType == TournamentType.Baker
                ? TaxPayEntrySource.SoftwareCheckIns
                : TaxPayEntrySource.SquadScores));
    }

    // A completed Baker with no stored count.
    public static TaxPayTournamentFacts CreateBakerCountMissing()
        => Create(type: TournamentType.Baker, entries: null, resultsRecorded: false);

    public static IReadOnlyCollection<TaxPayTournamentFacts> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: new TournamentId(Ulid.BogusString(faker)),
            name: faker.Company.CompanyName(),
            endDate: new DateOnly(2026, 1, 1).AddDays(faker.Random.Int(0, 364)),
            entries: faker.Random.Int(8, 120)))];
    }
}
