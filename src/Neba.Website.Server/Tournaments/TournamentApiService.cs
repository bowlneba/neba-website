using ErrorOr;

using Neba.Api.Contracts.Seasons;
using Neba.Api.Contracts.Seasons.ListSeasons;
using Neba.Api.Contracts.Seasons.ListTournamentsInSeason;
using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.History.Champions;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Schedule;

namespace Neba.Website.Server.Tournaments;

internal sealed class TournamentApiService(
    ApiExecutor executor,
    ISeasonsApi seasonsApi,
    ITournamentsApi tournamentsApi) : ITournamentApiService
{
    public async Task<ErrorOr<List<SeasonTournamentViewModel>>> GetTournamentsForSeasonAsync(
        SeasonViewModel season, CancellationToken ct = default)
    {
        var result = await executor.ExecuteAsync(
            "SeasonsApi",
            nameof(GetTournamentsForSeasonAsync),
            token => seasonsApi.ListTournamentsInSeasonAsync(season.Id, token),
            ct);

        return result.IsError
            ? result.Errors
            : result.Value.Items.Select(r => MapToViewModel(r, season.Label)).ToList();
    }

    public async Task<ErrorOr<List<SeasonTournamentViewModel>>> GetUpcomingTournamentsAsync(
        IReadOnlyCollection<SeasonViewModel> seasons, CancellationToken ct = default)
    {
        var result = await executor.ExecuteAsync(
            "TournamentsApi",
            nameof(GetUpcomingTournamentsAsync),
            token => tournamentsApi.ListUpcomingTournamentsAsync(token),
            ct);

        return result.IsError
            ? result.Errors
            : result.Value.Items
                .Select(r => MapToViewModel(r, UpcomingSchedule.ResolveSeasonLabel(r.StartDate, seasons)))
                .ToList();
    }

    public async Task<ErrorOr<List<SeasonViewModel>>> GetSeasonsAsync(CancellationToken ct = default)
    {
        var result = await executor.ExecuteAsync(
            "SeasonsApi",
            nameof(GetSeasonsAsync),
            seasonsApi.ListSeasonsAsync,
            ct);

        return result.IsError
            ? result.Errors
            : result.Value.Items.Select(MapToViewModel).ToList();
    }

    public async Task<ErrorOr<(IReadOnlyCollection<BowlerTitleSummaryViewModel> Summaries, IReadOnlyCollection<TitlesByYearViewModel> Years)>> GetChampionsDataAsync(CancellationToken ct = default)
    {
        var result = await executor.ExecuteAsync(
            "TournamentsApi",
            nameof(GetChampionsDataAsync),
            token => tournamentsApi.ListTournamentChampionsAsync(token),
            ct);

        if (result.IsError) return result.Errors;

        var items = result.Value.Items;
        return (items.ToTitleSummaries(), items.ToTitlesByYear());
    }

    public async Task<ErrorOr<EligibleBowlersViewModel>> GetEligibleBowlersAsync(
        string tournamentId, CancellationToken ct)
    {
        var result = await executor.ExecuteAsync(
            "TournamentsApi",
            nameof(GetEligibleBowlersAsync),
            token => tournamentsApi.ListEligibleBowlersAsync(tournamentId, token),
            ct);

        return result.IsError
            ? result.Errors
            : result.Value.ToViewModel();
    }

    private static SeasonViewModel MapToViewModel(SeasonResponse r) => new()
    {
        Id = r.Id,
        Description = r.Description,
        StartDate = r.StartDate,
        EndDate = r.EndDate,
    };

    private static SeasonTournamentViewModel MapToViewModel(
        SeasonTournamentResponse response, string seasonLabel)
    {
        var firstOilPattern = response.OilPatterns.FirstOrDefault();

        return new SeasonTournamentViewModel
        {
            Id = response.Id,
            Name = response.Name,
            Season = seasonLabel,
            StartDate = response.StartDate,
            EndDate = response.EndDate,
            TournamentType = response.TournamentType,
            Status = response.Status,
            // A Scheduled tournament hasn't run yet and hasn't been disqualified by anything, so
            // it should read as title eligible by default - the API's TitleEligible flag only
            // turns true once the tournament completes, so it can't be trusted as-is here.
            TitleEligible = response.Status == "Scheduled" || response.TitleEligible,
            EntryFee = response.EntryFee,
            RegistrationUrl = response.RegistrationUrl,
            AddedMoney = response.AddedMoney,
            SponsorMoney = response.SponsorMoney,
            NebaAddedMoney = response.NebaAddedMoney,
            TournamentLogoUrl = response.LogoUrl,
            BowlingCenterName = response.BowlingCenter?.Name,
            BowlingCenterCity = response.BowlingCenter?.City,
            Sponsor = response.Sponsors.FirstOrDefault()?.Name,
            Winners = response.Winners,
            TeamSize = response.TeamSize,
            Series = response.Series?.ToViewModel(),
            NextTournamentId = response.NextTournamentId,
            DefendingChampions = [.. response.DefendingChampions.Select(team => team.ToViewModel())],
            PatternName = firstOilPattern?.Name,
            PatternLength = firstOilPattern?.Length,
            PatternLengthCategory = response.PatternLengthCategory,
            SidePrizeFunds = [.. response.SidePrizeFunds.Select(f => new SeasonTournamentSidePrizeFundViewModel(f.Name, f.Total, [.. f.SponsorNames]))],
        };
    }
}