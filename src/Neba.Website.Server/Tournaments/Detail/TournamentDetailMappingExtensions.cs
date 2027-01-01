using Neba.Api.Contracts.Tournaments.GetTournament;

namespace Neba.Website.Server.Tournaments.Detail;

internal static class TournamentDetailMappingExtensions
{
    extension(TournamentDetailResponse response)
    {
        public TournamentDetailViewModel ToViewModel() => new()
        {
            Id = response.Id,
            Name = response.Name,
            SeasonDescription = response.Season,
            StartDate = response.StartDate,
            EndDate = response.EndDate,
            TournamentType = response.TournamentType,
            StatsEligible = response.StatsEligible,
            Status = response.Status,
            TitleEligible = response.TitleEligible,
            EntryFee = response.EntryFee,
            RegistrationUrl = response.RegistrationUrl,
            // Side prize fund money is added money too, so the headline and the breakdown include it.
            AddedMoney = FundMoney(response) is var fundMoney and > 0 ? (response.AddedMoney ?? 0m) + fundMoney : response.AddedMoney,
            NebaAddedMoney = response.NebaAddedMoney + response.SidePrizeFunds.SelectMany(f => f.Sources).Where(s => s.SponsorSlug is null).Sum(s => s.Amount),
            EntryCount = response.EntryCount,
            PatternLengthCategory = response.PatternLengthCategory,
            PatternRatioCategory = response.PatternRatioCategory,
            OilPatternRevealDateTime = response.OilPatternRevealDateTime,
            LogoUrl = response.LogoUrl,
            BowlingCenterName = response.BowlingCenter?.Name,
            BowlingCenterCity = response.BowlingCenter?.City,
            BowlingCenterState = response.BowlingCenter?.State,
            Sponsors = [.. response.Sponsors.Select(s => s.ToViewModel())],
            OilPatterns = [.. response.OilPatterns.Select(p => p.ToViewModel())],
            Winners = response.Winners,
            TeamSize = response.TeamSize,
            PreviousTournamentId = response.PreviousTournamentId,
            Series = response.Series?.ToViewModel(),
            DefendingChampions = [.. response.DefendingChampions.Select(team => team.ToViewModel())],
            Results = [.. response.Results.Select(r => r.ToViewModel())],
            SidePrizeFunds = [.. response.SidePrizeFunds.Select(f => f.ToViewModel(response.StartDate, response.EndDate))],
            Articles = [.. response.Articles.Select(a => a.ToViewModel())],
        };
    }

    private static decimal FundMoney(TournamentDetailResponse response)
        => response.SidePrizeFunds.Sum(f => f.Sources.Sum(s => s.Amount));

    extension(TournamentDetailSponsorResponse response)
    {
        public TournamentDetailSponsorViewModel ToViewModel() => new()
        {
            SponsorId = response.SponsorId,
            Name = response.Name,
            Slug = response.Slug,
            LogoUrl = response.LogoUrl,
            WebsiteUrl = response.WebsiteUrl,
            TagPhrase = response.TagPhrase,
            TitleSponsor = response.TitleSponsor,
            SponsorshipAmount = response.SponsorshipAmount,
        };
    }

    extension(TournamentDetailOilPatternResponse response)
    {
        public TournamentDetailOilPatternViewModel ToViewModel() => new()
        {
            Name = response.Name,
            Length = response.Length,
            Volume = response.Volume,
            LeftRatio = response.LeftRatio,
            RightRatio = response.RightRatio,
            Rounds = response.Rounds,
            KegelId = response.KegelId,
        };
    }

    extension(TournamentResultResponse response)
    {
        public TournamentResultViewModel ToViewModel() => new()
        {
            BowlerName = response.BowlerName,
            Place = response.Place,
            PrizeMoney = response.PrizeMoney,
            Points = response.Points,
            SideCutName = response.SideCutName,
            SideCutIndicator = response.SideCutIndicator,
        };
    }

    extension(TournamentSidePrizeFundResponse response)
    {
        public SidePrizeFundViewModel ToViewModel(DateOnly startDate, DateOnly endDate) => new()
        {
            Name = response.Name,
            Sentence = SidePrizeFundText.Sentence(response.MinimumAge, response.MaximumAge, response.Gender, startDate, endDate),
            Total = response.Total,
            Sources = [.. response.Sources.Select(s => new SidePrizeFundSourceViewModel(s.Name, s.SponsorSlug, s.LogoUrl, s.Amount))],
            Places = [.. response.Places.OrderBy(p => p.Place).Select(p => p.Amount)],
            Winners = [.. response.Winners.OrderBy(w => w.Place).Select(w => new TournamentResultViewModel
            {
                BowlerName = w.Name,
                Place = w.Place,
                PrizeMoney = w.Amount,
            })],
        };
    }

    extension(TournamentDetailArticleResponse response)
    {
        public TournamentDetailArticleViewModel ToViewModel() => new()
        {
            Title = response.Title,
            Slug = response.Slug,
        };
    }
}