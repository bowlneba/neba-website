using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayEntryCountResponseFactory
{
    public const int ValidYear = 2026;

    /// <summary>TotalEntries is the sum of the non-null Entries; IsFinal is true only when no line has a gap.</summary>
    public static TaxPayEntryCountResponse Create(
        int? year = null,
        IReadOnlyCollection<TaxPayTournamentEntryResponse>? tournaments = null)
    {
        var lines = tournaments ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            TotalEntries = lines.Sum(line => line.Entries ?? 0),
            IsFinal = lines.All(line => line.Gap is null),
            Tournaments = lines,
        };
    }

    public static IReadOnlyCollection<TaxPayEntryCountResponse> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            tournaments: TaxPayTournamentEntryResponseFactory.Bogus(3, SeededFaker.Create(seed.HasValue ? seed + i : null))))];
}
