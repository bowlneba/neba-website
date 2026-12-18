using Bogus;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayTournamentEntryResponseFactory
{
    public const string ValidName = "Test Open";
    public const int ValidEntries = 40;
    public const string ValidSource = TaxPayEntrySourceValues.SquadScores;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 14);
    public static readonly TournamentType ValidType = TournamentType.Singles;

    /// <summary>Pass <c>entries: null</c> for a Baker with no stored count.</summary>
    public static TaxPayTournamentEntryResponse Create(
        TournamentId? tournamentId = null,
        string? name = null,
        DateOnly? endDate = null,
        TournamentType? type = null,
        int? entries = ValidEntries,
        string? source = null,
        string? gap = null)
        => new()
        {
            TournamentId = (tournamentId ?? TournamentId.New()).Value.ToString(),
            Name = name ?? ValidName,
            EndDate = endDate ?? ValidEndDate,
            Type = (type ?? ValidType).Name,
            Entries = entries,
            Source = source ?? ((type ?? ValidType) == TournamentType.Baker ? TaxPayEntrySourceValues.SoftwareCheckIns : ValidSource),
            Gap = gap,
        };

    // Correlation: ids distinct, end dates inside 2026, entries 8 to 120, a Baker line uses the Software source.
    internal static IReadOnlyCollection<TaxPayTournamentEntryResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            name: faker.Company.CompanyName(),
            endDate: new DateOnly(2026, 1, 1).AddDays(faker.Random.Int(0, 364)),
            type: faker.PickRandom(TournamentType.List.ToArray()),
            entries: faker.Random.Int(8, 120)))];
    }

    public static IReadOnlyCollection<TaxPayTournamentEntryResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
