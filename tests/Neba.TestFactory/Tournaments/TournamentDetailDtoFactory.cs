using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournament;
using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Tournaments;

public static class TournamentDetailDtoFactory
{
    public const string ValidSeason = "2024-2025 Season";

    // A fixed anchor, so a seeded season name does not move with the calendar.
    private static readonly DateTime SeasonRefDate = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static TournamentDetailDto Create(
        TournamentId? id = null,
        string? name = null,
        string? season = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        bool? statsEligible = null,
        TournamentStatus? status = null,
        bool? titleEligible = null,
        TournamentType? tournamentType = null,
        decimal? entryFee = null,
        Uri? registrationUrl = null,
        TournamentDetailBowlingCenterDto? bowlingCenter = null,
        IReadOnlyCollection<TournamentDetailSponsorDto>? sponsors = null,
        decimal? addedMoney = null,
        decimal? sponsorMoney = null,
        decimal? nebaAddedMoney = null,
        int? reservations = null,
        PatternLengthCategory? patternLengthCategory = null,
        PatternRatioCategory? patternRatioCategory = null,
        IReadOnlyCollection<TournamentDetailOilPatternDto>? oilPatterns = null,
        Uri? logoUrl = null,
        IReadOnlyCollection<Name>? winners = null,
        IReadOnlyCollection<TournamentResultDto>? results = null,
        int? entryCount = null,
        IReadOnlyCollection<TournamentDetailArticleDto>? articles = null,
        int? teamSize = null,
        IReadOnlyCollection<DefendingTeamDto>? defendingChampions = null,
        TournamentSeriesDto? series = null,
        TournamentId? previousTournamentId = null,
        bool? hasOilPattern = null,
        bool missingFinalsRatio = false)
            => new()
            {
                Id = id ?? TournamentId.New(),
                Name = name ?? "Test Tournament",
                Season = season ?? ValidSeason,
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
                HasOilPattern = hasOilPattern ?? oilPatterns?.Count > 0,
                MissingFinalsRatio = missingFinalsRatio,
                LogoUrl = logoUrl,
                Winners = winners ?? [],
                Results = results ?? [],
                EntryCount = entryCount,
                Articles = articles ?? [],
                TeamSize = teamSize ?? 1,
                DefendingChampions = defendingChampions ?? [],
                Series = series,
                PreviousTournamentId = previousTournamentId,
            };

    public static IReadOnlyCollection<TournamentDetailDto> Bogus(int count, int? seed = null)
    {
        var winners = NameFactory.Bogus(count * 200, seed).ToArray();
        var bowlingCenters = TournamentDetailBowlingCenterDtoFactory.Bogus(10, seed).ToArray();
        var sponsors = TournamentDetailSponsorDtoFactory.Bogus(25, seed).ToArray();
        var oilPatterns = TournamentDetailOilPatternDtoFactory.Bogus(20, seed).ToArray();
        var articles = TournamentDetailArticleDtoFactory.Bogus(10, seed).ToArray();

        var faker = new Faker<TournamentDetailDto>()
            .CustomInstantiator(f => new()
            {
                Id = new TournamentId(Ulid.BogusString(f)),
                Name = f.Random.Words(3),
                Season = $"{f.Date.Past(10, SeasonRefDate).Year} Season",
                StartDate = DateOnly.FromDateTime(f.Date.Future()),
                EndDate = DateOnly.FromDateTime(f.Date.Future()),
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
                HasOilPattern = false,
                MissingFinalsRatio = false,
                LogoUrl = f.Random.Bool() ? new Uri(f.Internet.Url()) : null,
                Winners = [.. f.PickRandom(winners, f.Random.Int(0, 3))],
                Results = TournamentResultDtoFactory.Bogus(f.Random.Int(0, 10), f),
                EntryCount = f.Random.Int(0, 100),
                Articles = [.. f.PickRandom(articles, f.Random.Int(0, 2))],
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return [.. faker.Generate(count).Select(detail => detail with { HasOilPattern = detail.OilPatterns.Count > 0 })];
    }

    public static IReadOnlyCollection<TournamentDetailDto> Bogus(int count, Faker parentFaker)
    {
        ArgumentNullException.ThrowIfNull(parentFaker);
        return Bogus(count, seed: parentFaker.Random.Int());
    }
}