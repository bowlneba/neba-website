using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

namespace Neba.TestFactory.OilPatterns;

public static class OilPatternTournamentResponseFactory
{
    public const string ValidTournamentId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E";
    public const string ValidName = "Spring Classic";
    public const string ValidSeason = "2026 Season";
    public static readonly DateOnly ValidDate = new(2026, 3, 14);

    public static OilPatternTournamentResponse Create(
        string? tournamentId = null,
        string? name = null,
        string? season = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null)
        => new()
        {
            TournamentId = tournamentId ?? ValidTournamentId,
            Name = name ?? ValidName,
            Season = season ?? ValidSeason,
            StartDate = startDate ?? ValidDate,
            EndDate = endDate ?? startDate ?? ValidDate
        };

    public static IReadOnlyCollection<OilPatternTournamentResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<OilPatternTournamentResponse>()
            .CustomInstantiator(f =>
            {
                var start = f.Date.BetweenDateOnly(new DateOnly(2020, 1, 1), new DateOnly(2026, 12, 31));

                return new()
                {
                    TournamentId = Ulid.BogusString(f),
                    Name = f.Random.Words(2),
                    Season = start.Year + " Season",
                    StartDate = start,
                    EndDate = start
                };
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}