using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayEntryCountDtoFactory
{
    public const int ValidYear = 2026;

    public static TaxPayEntryCountDto Create(
        int? year = null,
        IReadOnlyList<TaxPayTournamentEntryDto>? tournaments = null)
    {
        var lines = tournaments ?? [];

        return new TaxPayEntryCountDto
        {
            Year = year ?? ValidYear,
            TotalEntries = lines.Sum(line => line.Entries ?? 0),
            IsFinal = lines.All(line => line.Gap is null),
            Tournaments = lines
        };
    }

    public static IReadOnlyCollection<TaxPayEntryCountDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            year: ValidYear + index,
            tournaments:
            [
                TaxPayTournamentEntryDtoFactory.Bogus(1, faker).Single(),
                TaxPayTournamentEntryDtoFactory.Create(
                    id: new TournamentId(Ulid.BogusString(faker)), name: faker.Company.CompanyName(),
                    endDate: new DateOnly(2026, 9, 1), type: TournamentType.Baker.Name, entries: null,
                    source: TaxPayEntrySourceValues.SoftwareCheckIns, gap: TaxPayCountGapValues.CountMissing)
            ]))];
    }
}