using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetOilPatternRecord;

namespace Neba.TestFactory.Tournaments;

public static class OilPatternTournamentDtoFactory
{
    public const string ValidName = "Spring Classic";
    public const string ValidSeason = "2026 Season";
    public static readonly DateOnly ValidStartDate = new(2026, 3, 14);

    internal static OilPatternTournamentDto Create(
        TournamentId? id = null,
        string? name = null,
        string? season = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null)
        => new()
        {
            Id = id ?? TournamentId.New(),
            Name = name ?? ValidName,
            Season = season ?? ValidSeason,
            StartDate = startDate ?? ValidStartDate,
            EndDate = endDate ?? startDate ?? ValidStartDate
        };

    internal static IReadOnlyCollection<OilPatternTournamentDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<OilPatternTournamentDto>()
            .CustomInstantiator(f =>
            {
                var startDate = f.Date.BetweenDateOnly(new DateOnly(2020, 1, 1), new DateOnly(2026, 12, 31));

                return new()
                {
                    Id = new TournamentId(Ulid.BogusString(f)),
                    Name = f.Random.Words(2),
                    Season = $"{startDate.Year} Season",
                    StartDate = startDate,
                    EndDate = startDate.AddDays(f.Random.Int(0, 1))
                };
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
