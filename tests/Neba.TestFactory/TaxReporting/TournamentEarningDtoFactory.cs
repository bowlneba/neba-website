using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class TournamentEarningDtoFactory
{
    public const string ValidTournamentName = TournamentFactory.ValidName;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);
    public const int ValidPlace = 1;
    public const decimal ValidAmount = 1_200m;

    public static TournamentEarningDto Create(
        TournamentId? tournamentId = null, string? tournamentName = null, DateOnly? endDate = null, int? place = null, decimal? amount = null,
        bool? isScholarship = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentId.New(),
            TournamentName = tournamentName ?? ValidTournamentName,
            EndDate = endDate ?? ValidEndDate,
            Place = place ?? ValidPlace,
            Amount = amount ?? ValidAmount,
            IsScholarship = isScholarship ?? false
        };

    // Correlation: end dates ascending through 2026, like the read's order.
    internal static IReadOnlyCollection<TournamentEarningDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var start = new DateOnly(2026, 1, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            tournamentName: faker.Random.Words(2),
            endDate: start.AddDays(i * 14),
            place: faker.Random.Int(1, 40),
            amount: Math.Round(faker.Random.Decimal(25, 2_500), 2)))];
    }

    public static IReadOnlyCollection<TournamentEarningDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}