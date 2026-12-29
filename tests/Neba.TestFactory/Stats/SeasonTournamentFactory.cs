using Bogus;

using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Stats;

internal static class SeasonTournamentFactory
{
    public static readonly DateOnly ValidStartDate = new(2026, 3, 1);
    public static readonly DateOnly ValidEndDate = new(2026, 3, 1);
    public const bool ValidStatsEligible = true;
    public static readonly TournamentType ValidType = TournamentType.Singles;

    public static SeasonTournament Create(
        TournamentId? id = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        bool? statsEligible = null,
        TournamentType? type = null)
        => new(
            id ?? TournamentId.New(),
            startDate ?? ValidStartDate,
            endDate ?? ValidEndDate,
            statsEligible ?? ValidStatsEligible,
            type ?? ValidType);

    public static IReadOnlyCollection<SeasonTournament> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SeasonTournament(
                TournamentId.New(),
                new DateOnly(2026, faker.Random.Int(1, 11), faker.Random.Int(1, 28)),
                new DateOnly(2026, 12, 31),
                faker.Random.Bool(),
                faker.PickRandom(TournamentType.List.ToArray())))];
    }
}
