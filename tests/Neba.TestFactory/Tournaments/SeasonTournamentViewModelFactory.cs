using Neba.ServiceDefaults.Time;
using Neba.Website.Server.Tournaments;
using Neba.Website.Server.Tournaments.Schedule;

namespace Neba.TestFactory.Tournaments;

public static class SeasonTournamentViewModelFactory
{
    public const string ValidId = "2026-01-singles";
    public const string ValidName = "Granite State Open";
    public const string ValidSeason = "2026";
    public const string ValidPatternName = "Shark";
    public const string ValidTournamentType = "Singles";

    public static readonly DateOnly ValidStartDate = NebaTime.Today(TimeProvider.System).AddDays(14);
    public static readonly DateOnly ValidEndDate = NebaTime.Today(TimeProvider.System).AddDays(14);

    public static SeasonTournamentViewModel Create(
        string? id = null,
        string? name = null,
        string? season = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        string? tournamentType = null,
        string? status = null,
        bool? titleEligible = null,
        decimal? sponsorMoney = null,
        decimal? nebaAddedMoney = null,
        int? teamSize = null,
        IReadOnlyList<DefendingTeamViewModel>? defendingChampions = null,
        TournamentSeriesViewModel? series = null,
        string? nextTournamentId = null,
        IReadOnlyList<SeasonTournamentSidePrizeFundViewModel>? sidePrizeFunds = null)
        => new()
        {
            Id = id ?? ValidId,
            Name = name ?? ValidName,
            Season = season ?? ValidSeason,
            StartDate = startDate ?? ValidStartDate,
            EndDate = endDate ?? ValidEndDate,
            TournamentType = tournamentType ?? ValidTournamentType,
            Status = status ?? "Scheduled",
            TitleEligible = titleEligible ?? true,
            EntryFee = 95m,
            RegistrationUrl = new Uri("https://www.bowlneba.com/register", UriKind.Absolute),
            BowlingCenterName = "Striker Lanes",
            BowlingCenterCity = "Manchester, NH",
            Sponsor = "Acme Bowling",
            TournamentLogoUrl = new Uri("https://cdn.bowlneba.com/logos/granite-state-open.png", UriKind.Absolute),
            AddedMoney = 1500m,
            SponsorMoney = sponsorMoney ?? 1500m,
            NebaAddedMoney = nebaAddedMoney ?? 0m,
            Entries = 52,
            MaxEntries = 80,
            PatternName = ValidPatternName,
            PatternLength = 43,
            PatternLengthCategory = "Medium",
            Winners = ["Alex Example"],
            TeamSize = teamSize ?? 1,
            DefendingChampions = defendingChampions ?? [],
            Series = series,
            NextTournamentId = nextTournamentId,
            SidePrizeFunds = sidePrizeFunds ?? [],
        };

    public static IReadOnlyCollection<SeasonTournamentViewModel> Bogus(int count, int? seed = null)
    {
        var tournamentTypeOptions = new[] { "Singles", "Doubles", "Trios", "Baker", "Senior", "Women", "Senior / Women", "Invitational" };

        var faker = new Faker<SeasonTournamentViewModel>()
            .CustomInstantiator(f =>
            {
                var start = f.Date.BetweenDateOnly(NebaTime.Today(TimeProvider.System).AddDays(-180), NebaTime.Today(TimeProvider.System).AddDays(180));
                var end = start.AddDays(f.Random.Int(0, 2));
                var entries = f.Random.Int(20, 120);
                var maxEntries = entries + f.Random.Int(0, 40);

                return new SeasonTournamentViewModel
                {
                    Id = f.Random.ReplaceNumbers("####-##-???"),
                    Name = f.Company.CompanyName() + " Open",
                    Season = f.Random.Int(2019, 2030).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    StartDate = start,
                    EndDate = end,
                    TournamentType = f.PickRandom(tournamentTypeOptions),
                    Status = f.PickRandom("Scheduled", "Completed", "Truncated", "Cancelled"),
                    TitleEligible = f.Random.Bool(),
                    EntryFee = f.Random.Decimal(60, 180),
                    RegistrationUrl = new Uri(f.Internet.UrlWithPath(), UriKind.Absolute),
                    BowlingCenterName = f.Company.CompanyName() + " Lanes",
                    BowlingCenterCity = f.Address.City(),
                    Sponsor = f.Company.CompanyName(),
                    TournamentLogoUrl = new Uri(f.Internet.UrlWithPath(), UriKind.Absolute),
                    AddedMoney = f.Random.Decimal(0, 5000),
                    SponsorMoney = f.Random.Decimal(0, 3000),
                    NebaAddedMoney = f.Random.Decimal(0, 2000),
                    Entries = entries,
                    MaxEntries = maxEntries,
                    PatternName = f.Random.Word(),
                    PatternLength = f.Random.Int(35, 52),
                    PatternLengthCategory = f.PickRandom("Short", "Medium", "Long"),
                    Winners = [f.Name.FullName(), f.Name.FullName()],
                };
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }

    public static IReadOnlyCollection<SeasonTournamentViewModel> Bogus(int count, Faker parentFaker)
    {
        ArgumentNullException.ThrowIfNull(parentFaker);
        return Bogus(count, seed: parentFaker.Random.Int());
    }
}