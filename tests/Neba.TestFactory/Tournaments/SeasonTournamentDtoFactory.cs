using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListTournamentsInSeason;
using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Seasons;

namespace Neba.TestFactory.Tournaments;

public static class SeasonTournamentDtoFactory
{
    public static SeasonTournamentDto Create(
        TournamentId? id = null,
        string? name = null,
        SeasonTournamentSeasonDto? season = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        bool? statsEligible = null,
        TournamentStatus? status = null,
        bool? titleEligible = null,
        TournamentType? tournamentType = null,
        decimal? entryFee = null,
        Uri? registrationUrl = null,
        SeasonTournamentBowlingCenterDto? bowlingCenter = null,
        IReadOnlyCollection<SeasonTournamentSponsorDto>? sponsors = null,
        decimal? addedMoney = null,
        decimal? sponsorMoney = null,
        decimal? nebaAddedMoney = null,
        int? reservations = null,
        PatternLengthCategory? patternLengthCategory = null,
        PatternRatioCategory? patternRatioCategory = null,
        IReadOnlyCollection<SeasonTournamentOilPatternDto>? oilPatterns = null,
        Uri? logoUrl = null,
        IReadOnlyCollection<Name>? winners = null,
        int? teamSize = null,
        IReadOnlyCollection<DefendingTeamDto>? defendingChampions = null,
        TournamentSeriesDto? series = null,
        TournamentId? nextTournamentId = null)
            => new()
            {
                Id = id ?? TournamentId.New(),
                Name = name ?? "Test Tournament",
                Season = season ?? new SeasonTournamentSeasonDto { Id = SeasonId.New(), Description = SeasonDtoFactory.ValidDescription, StartDate = SeasonDtoFactory.ValidStartDate, EndDate = SeasonDtoFactory.ValidEndDate },
                StartDate = startDate ?? NebaTime.Today(TimeProvider.System),
                EndDate = endDate ?? NebaTime.Today(TimeProvider.System),
                StatsEligible = statsEligible ?? true,
                Status = status?.Name ?? TournamentStatus.Scheduled.Name,
                TitleEligible = titleEligible ?? false,
                TournamentType = tournamentType?.Name ?? TournamentType.Singles.Name,
                EntryFee = entryFee,
                RegistrationUrl = registrationUrl ?? new Uri("https://example.com/register"),
                BowlingCenter = bowlingCenter,
                Sponsors = sponsors ?? [],
                AddedMoney = addedMoney,
                SponsorMoney = sponsorMoney,
                NebaAddedMoney = nebaAddedMoney ?? 0m,
                Reservations = reservations,
                PatternLengthCategory = patternLengthCategory?.Name,
                PatternRatioCategory = patternRatioCategory?.Name,
                OilPatterns = oilPatterns ?? [],
                LogoUrl = logoUrl,
                Winners = winners ?? [],
                TeamSize = teamSize ?? 1,
                DefendingChampions = defendingChampions ?? [],
                Series = series,
                NextTournamentId = nextTournamentId
            };

    public static IReadOnlyCollection<SeasonTournamentDto> Bogus(int count, int? seed = null)
    {
        var seasons = SeasonDtoFactory.Bogus(5, seed)
            .Select(season => new SeasonTournamentSeasonDto
            {
                Id = season.Id,
                Description = season.Description,
                StartDate = season.StartDate,
                EndDate = season.EndDate
            })
            .ToArray();
        var winners = NameFactory.Bogus(count * 200, seed).ToArray();
        var bowlingCenters = SeasonTournamentBowlingCenterDtoFactory.Bogus(10, seed).ToArray();
        var sponsors = SeasonTournamentSponsorDtoFactory.Bogus(25, seed).ToArray();
        var oilPatterns = SeasonTournamentOilPatternDtoFactory.Bogus(20, seed).ToArray();

        var faker = new Faker<SeasonTournamentDto>()
            .CustomInstantiator(f =>
            {
                var startDate = DateOnly.FromDateTime(f.Date.Future());
                return new()
                {
                    Id = new TournamentId(Ulid.BogusString(f)),
                    Name = f.Random.Words(3),
                    Season = f.PickRandom(seasons),
                    StartDate = startDate,
                    EndDate = startDate.AddDays(f.Random.Int(0, 3)),
                    StatsEligible = f.Random.Bool(),
                    Status = f.PickRandom(TournamentStatus.List.ToArray()).Name,
                    TitleEligible = f.Random.Bool(),
                    TournamentType = f.PickRandom(TournamentType.List.ToArray()).Name,
                    EntryFee = f.Random.Decimal(50, 200),
                    RegistrationUrl = new Uri(f.Internet.Url()),
                    BowlingCenter = f.PickRandom(bowlingCenters),
                    Sponsors = [.. f.PickRandom(sponsors, f.Random.Int(0, 2))],
                    AddedMoney = f.Random.Decimal(0, 5000),
                    SponsorMoney = f.Random.Decimal(0, 3000),
                    NebaAddedMoney = f.Random.Decimal(0, 2000),
                    Reservations = f.Random.Int(0, 100),
                    PatternLengthCategory = f.PickRandom(PatternLengthCategory.List.ToArray())?.Name,
                    PatternRatioCategory = f.PickRandom(PatternRatioCategory.List.ToArray())?.Name,
                    OilPatterns = [.. f.PickRandom(oilPatterns, f.Random.Int(0, 2))],
                    LogoUrl = f.Random.Bool() ? new Uri(f.Internet.Url()) : null,
                    Winners = [.. f.PickRandom(winners, f.Random.Int(0, 3))]
                };
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }

    public static IReadOnlyCollection<SeasonTournamentDto> Bogus(int count, Faker parentFaker)
    {
        ArgumentNullException.ThrowIfNull(parentFaker);
        return Bogus(count, seed: parentFaker.Random.Int());
    }
}