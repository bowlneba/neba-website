using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Tournaments;

public static class TournamentDetailResponseFactory
{
    public const string ValidId = "01JSTX1234567890ABCDEFGHIJ";
    public const string ValidName = "Spring Open";
    public const string ValidSeason = "2024-2025 Season";

    // A fixed anchor, so a seeded season name does not move with the calendar.
    private static readonly DateTime SeasonRefDate = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static TournamentDetailResponse Create(
        string? id = null,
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
        decimal? addedMoney = null,
        decimal? sponsorMoney = null,
        decimal? nebaAddedMoney = null,
        int? reservations = null,
        int? entryCount = null,
        string? patternLengthCategory = null,
        string? patternRatioCategory = null,
        DateTimeOffset? oilPatternRevealDateTime = null,
        Uri? logoUrl = null,
        string? logoContainer = null,
        string? logoPath = null,
        string? logoContentType = null,
        long? logoSizeInBytes = null,
        TournamentDetailBowlingCenterResponse? bowlingCenter = null,
        IReadOnlyCollection<TournamentDetailSponsorResponse>? sponsors = null,
        IReadOnlyCollection<TournamentDetailOilPatternResponse>? oilPatterns = null,
        IReadOnlyCollection<string>? winners = null,
        IReadOnlyCollection<TournamentResultResponse>? results = null,
        IReadOnlyCollection<TournamentDetailArticleResponse>? articles = null,
        int? teamSize = null,
        string? previousTournamentId = null,
        IReadOnlyCollection<DefendingTeamResponse>? defendingChampions = null,
        TournamentSeriesResponse? series = null,
        bool? hasOilPattern = null,
        bool missingFinalsRatio = false,
        IReadOnlyCollection<TournamentSidePrizeFundResponse>? sidePrizeFunds = null)
        => new()
        {
            Id = id ?? ValidId,
            Name = name ?? ValidName,
            Season = season ?? ValidSeason,
            StartDate = startDate ?? NebaTime.Today(TimeProvider.System),
            EndDate = endDate ?? NebaTime.Today(TimeProvider.System),
            StatsEligible = statsEligible ?? true,
            Status = status?.Name ?? TournamentStatus.Scheduled.Name,
            TitleEligible = titleEligible ?? false,
            TournamentType = tournamentType?.Name ?? TournamentType.Singles.Name,
            EntryFee = entryFee,
            RegistrationUrl = registrationUrl,
            AddedMoney = addedMoney,
            SponsorMoney = sponsorMoney,
            NebaAddedMoney = nebaAddedMoney ?? 0m,
            Reservations = reservations,
            EntryCount = entryCount,
            PatternLengthCategory = patternLengthCategory,
            PatternRatioCategory = patternRatioCategory,
            OilPatternRevealDateTime = oilPatternRevealDateTime,
            LogoUrl = logoUrl,
            LogoContainer = logoContainer,
            LogoPath = logoPath,
            LogoContentType = logoContentType,
            LogoSizeInBytes = logoSizeInBytes,
            BowlingCenter = bowlingCenter,
            Sponsors = sponsors ?? [],
            OilPatterns = oilPatterns ?? [],
            HasOilPattern = hasOilPattern ?? oilPatterns?.Count > 0,
            MissingFinalsRatio = missingFinalsRatio,
            Winners = winners ?? [],
            Results = results ?? [],
            Articles = articles ?? [],
            SidePrizeFunds = sidePrizeFunds ?? [],
            TeamSize = teamSize ?? 1,
            PreviousTournamentId = previousTournamentId,
            DefendingChampions = defendingChampions ?? [],
            Series = series,
        };

    public static IReadOnlyCollection<TournamentDetailResponse> Bogus(int count, int? seed = null)
    {
        var bowlingCenters = TournamentDetailBowlingCenterResponseFactory.Bogus(10, seed).ToArray();
        var sponsors = TournamentDetailSponsorResponseFactory.Bogus(25, seed).ToArray();
        var oilPatterns = TournamentDetailOilPatternResponseFactory.Bogus(20, seed).ToArray();
        var winners = NameFactory.Bogus(count * 200, seed).ToArray();
        var articles = TournamentDetailArticleResponseFactory.Bogus(10, seed).ToArray();

        var faker = new Faker<TournamentDetailResponse>()
            .CustomInstantiator(f => new()
            {
                Id = Ulid.BogusString(f),
                Name = f.Random.Words(3),
                Season = $"{f.Date.Past(10, SeasonRefDate).Year}-{f.Date.Past(10, SeasonRefDate).Year + 1} Season",
                StartDate = DateOnly.FromDateTime(f.Date.Future()),
                EndDate = DateOnly.FromDateTime(f.Date.Future()),
                StatsEligible = f.Random.Bool(),
                Status = f.PickRandom(TournamentStatus.List.ToArray()).Name,
                TitleEligible = f.Random.Bool(),
                TournamentType = f.PickRandom(TournamentType.List.ToArray()).Name,
                EntryFee = f.Random.Decimal(50, 200),
                RegistrationUrl = f.Random.Bool() ? new Uri(f.Internet.Url()) : null,
                AddedMoney = f.Random.Decimal(0, 5000),
                SponsorMoney = f.Random.Decimal(0, 3000),
                NebaAddedMoney = f.Random.Decimal(0, 2000),
                Reservations = f.Random.Int(0, 100),
                EntryCount = f.Random.Int(0, 100),
                PatternLengthCategory = f.PickRandom(PatternLengthCategory.List.ToArray())?.Name,
                PatternRatioCategory = f.PickRandom(PatternRatioCategory.List.ToArray())?.Name,
                OilPatternRevealDateTime = f.Random.Bool() ? f.Date.FutureOffset(1) : null,
                LogoUrl = f.Random.Bool() ? new Uri(f.Internet.Url()) : null,
                BowlingCenter = f.Random.Bool() ? f.PickRandom(bowlingCenters) : null,
                Sponsors = [.. f.PickRandom(sponsors, f.Random.Int(0, 2))],
                OilPatterns = [.. f.PickRandom(oilPatterns, f.Random.Int(0, 2))],
                HasOilPattern = false,
                Winners = [.. f.PickRandom(winners, f.Random.Int(0, 3)).Select(w => w.ToDisplayName())],
                Results = TournamentResultResponseFactory.Bogus(f.Random.Int(0, 10), f),
                Articles = [.. f.PickRandom(articles, f.Random.Int(0, 2))],
                SidePrizeFunds = [],
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return [.. faker.Generate(count).Select(detail => detail with { HasOilPattern = detail.OilPatterns.Count > 0 })];
    }

    public static IReadOnlyCollection<TournamentDetailResponse> Bogus(int count, Faker parentFaker)
    {
        ArgumentNullException.ThrowIfNull(parentFaker);
        return Bogus(count, seed: parentFaker.Random.Int());
    }
}