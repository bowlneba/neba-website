using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayTournamentEntryDtoFactory
{
    public const string ValidName = "Spring Open";
    public const int ValidEntries = 40;
    public static readonly DateOnly ValidEndDate = new(2026, 3, 1);

    public static TaxPayTournamentEntryDto Create(
        TournamentId? id = null,
        string? name = null,
        DateOnly? endDate = null,
        string? type = null,
        int entries = ValidEntries,
        string? source = null,
        string? gap = null)
        => new(
            id ?? TournamentId.New(),
            name ?? ValidName,
            endDate ?? ValidEndDate,
            type ?? TournamentType.Singles.Name,
            entries,
            source ?? TaxPayEntrySourceValues.Registrations,
            gap);

    internal static IReadOnlyCollection<TaxPayTournamentEntryDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: new TournamentId(Ulid.BogusString(faker)),
            name: faker.Company.CompanyName(),
            entries: faker.Random.Int(8, 120)))];
    }

    public static IReadOnlyCollection<TaxPayTournamentEntryDto> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}