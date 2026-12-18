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
                new TaxPayTournamentEntryDto(
                    new TournamentId(Ulid.BogusString(faker)), faker.Company.CompanyName(), new DateOnly(2026, 3, 1),
                    TournamentType.Singles.Name, faker.Random.Int(8, 120), TaxPayEntrySourceValues.SquadScores, null),
                new TaxPayTournamentEntryDto(
                    new TournamentId(Ulid.BogusString(faker)), faker.Company.CompanyName(), new DateOnly(2026, 9, 1),
                    TournamentType.Baker.Name, null, TaxPayEntrySourceValues.SoftwareCheckIns,
                    TaxPayCountGapValues.CountMissing)
            ]))];
    }
}
