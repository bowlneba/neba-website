using Bunit;
using Bunit.TestDoubles;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.ListSeriesFinales;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.EditTournamentLogo;
using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.History.Champions;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments;
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Schedule;

using Refit.Testing;

using TournamentsPage = Neba.Website.Server.Tournaments.Schedule.Tournaments;

namespace Neba.Website.Tests.Tournaments.Schedule;

[UnitTest]
[Component("Website.Tournaments.Schedule.Tournaments")]
public sealed class TournamentsPageTests : IDisposable
{
    private readonly BunitContext _ctx;
    private readonly FakeTournamentDataService _dataService;
    private readonly BunitAuthorizationContext _authContext;
    private readonly ToastService _toastService;
    private readonly Mock<ITournamentsApi> _tournamentsApi = new(MockBehavior.Strict);
    private readonly Mock<ISeriesApi> _seriesApi = new(MockBehavior.Strict);
    private readonly List<IDisposable> _disposables = [];

    public TournamentsPageTests()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddRouting();

        _authContext = _ctx.AddAuthorization();
        _authContext.SetNotAuthorized();

        _dataService = new FakeTournamentDataService();
        _ctx.Services.AddSingleton<ITournamentApiService>(_dataService);

        var mockStopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        mockStopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        mockStopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _toastService = new ToastService();

        _ctx.Services.AddSingleton(_tournamentsApi.Object);
        _ctx.Services.AddSingleton(_seriesApi.Object);
        SetupFinales();
        _ctx.Services.AddSingleton(sp => new ApiExecutor(mockStopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(TimeProvider.System);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }

    private void SetupFinales(params SeriesFinaleSummaryResponse[] finales)
    {
        var response = new StubApiResponse<CollectionResponse<SeriesFinaleSummaryResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = new CollectionResponse<SeriesFinaleSummaryResponse> { Items = finales },
        };
        _disposables.Add(response);
        _seriesApi.Setup(x => x.ListSeriesFinalesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    private static SeriesFinaleSummaryResponse FinaleOn(
        DateOnly date, string seasonId, string seriesName = "Vincent Hall Memorial Series", string? center = null)
        => SeriesFinaleSummaryResponseFactory.Create(
            seriesName: seriesName,
            seasonId: seasonId,
            finale: SeriesFinaleResponseFactory.Create(date: date, bowlingCenterName: center));

    private SeasonViewModel ArrangeCurrentSeasonWithTournament(string tournamentName = "Spring Classic")
    {
        var season = MakeSeason(NebaTime.Today(TimeProvider.System).Year);
        _dataService.Seasons = [season];
        _dataService.SeasonData[season.Label] =
        [
            SeasonTournamentViewModelFactory.Create(
                id: "upcoming", name: tournamentName, season: season.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(10),
                endDate: NebaTime.Today(TimeProvider.System).AddDays(10)),
        ];
        return season;
    }

    [Fact(DisplayName = "Should render hero and upcoming tournament card for current season route")]
    public void Render_ShouldShowHeroAndUpcomingCard_WhenCurrentSeasonLoaded()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var nextSeason = MakeSeason(currentYear + 1);

        var upcoming = SeasonTournamentViewModelFactory.Create(
            id: "upcoming",
            name: "Spring Classic",
            season: currentSeason.Label,
            startDate: NebaTime.Today(TimeProvider.System).AddDays(10),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(10));
        var past = SeasonTournamentViewModelFactory.Create(
            id: "past",
            name: "Last Winter Open",
            season: currentSeason.Label,
            startDate: NebaTime.Today(TimeProvider.System).AddDays(-40),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(-38));

        _dataService.Seasons = [currentSeason, nextSeason];
        _dataService.SeasonData[currentSeason.Label] = [upcoming, past];

        // Act — no year param → defaults to current season
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Markup.ShouldContain("Next upcoming tournament");
        cut.Markup.ShouldContain("Spring Classic");
        _dataService.RequestedSeasons.ShouldContain(currentSeason.Label);
    }

    [Fact(DisplayName = "Should open the edit-logo modal for the selected tournament when an authorized user clicks a card's edit-logo button")]
    public async Task EditLogo_ShouldOpenModalForTournament_WhenAuthorizedUserClicksCardButton()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Neba.Api.Contracts.Security.Permissions.EditTournamentLogo.PolicyName);
        _ctx.JSInterop.SetupModule("./Components/FileUpload.razor.js")
            .Setup<string?[]>("getPreviewUrls", _ => true).SetResult([]);

        var currentSeason = MakeSeason(NebaTime.Today(TimeProvider.System).Year);
        var upcoming = SeasonTournamentViewModelFactory.Create(
            id: "upcoming",
            name: "Spring Classic",
            season: currentSeason.Label,
            startDate: NebaTime.Today(TimeProvider.System).AddDays(10),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(10));

        _dataService.Seasons = [currentSeason];
        _dataService.SeasonData[currentSeason.Label] = [upcoming];

        var cut = _ctx.Render<TournamentsPage>();

        // Act
        await cut.Find(".tournament-upcoming-card button.logo-edit-button").ClickAsync();

        // Assert
        cut.Find(".elm-subtitle").TextContent.Trim().ShouldBe("Spring Classic");
    }

    [Fact(DisplayName = "Should keep the tournament list and show a saved toast when the reload after a logo save fails")]
    public async Task EditLogo_ShouldKeepListAndToast_WhenReloadAfterSaveFails()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Neba.Api.Contracts.Security.Permissions.EditTournamentLogo.PolicyName);
        _ctx.JSInterop.SetupModule("./Components/FileUpload.razor.js")
            .Setup<string?[]>("getPreviewUrls", _ => true).SetResult([]);

        var currentSeason = MakeSeason(NebaTime.Today(TimeProvider.System).Year);
        var upcoming = SeasonTournamentViewModelFactory.Create(
            id: "upcoming",
            name: "Spring Classic",
            season: currentSeason.Label,
            startDate: NebaTime.Today(TimeProvider.System).AddDays(10),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(10));

        _dataService.Seasons = [currentSeason];
        _dataService.SeasonData[currentSeason.Label] = [upcoming];
        _dataService.FailTournamentLoadsAfter = 1;

        using var saveResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _tournamentsApi
            .Setup(x => x.EditTournamentLogoAsync("upcoming", It.IsAny<EditTournamentLogoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(saveResponse);

        var cut = _ctx.Render<TournamentsPage>();
        await cut.Find(".tournament-upcoming-card button.logo-edit-button").ClickAsync();
        await cut.Find(".elm-link-danger").ClickAsync();

        // Act
        await cut.Find("button.neba-btn-primary").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Spring Classic");
        cut.Markup.ShouldNotContain("Tournament data is currently unavailable.");
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Title.ShouldBe("Logo Saved");
    }

    [Fact(DisplayName = "Should keep next season's upcoming list when the upcoming reload after a logo save fails")]
    public async Task EditLogo_ShouldKeepUpcomingList_WhenUpcomingReloadAfterSaveFails()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Neba.Api.Contracts.Security.Permissions.EditTournamentLogo.PolicyName);
        _ctx.JSInterop.SetupModule("./Components/FileUpload.razor.js")
            .Setup<string?[]>("getPreviewUrls", _ => true).SetResult([]);

        var year = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(year);
        var nextSeason = MakeSeason(year + 1);
        var nextSeasonTournament = SeasonTournamentViewModelFactory.Create(
            id: "next-season",
            name: "Next Season Opener",
            season: nextSeason.Label,
            startDate: new DateOnly(year + 1, 6, 1),
            endDate: new DateOnly(year + 1, 6, 1));

        _dataService.Seasons = [currentSeason, nextSeason];
        _dataService.SeasonData[currentSeason.Label] = [];
        _dataService.SeasonData[nextSeason.Label] = [nextSeasonTournament];

        using var saveResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _tournamentsApi
            .Setup(x => x.EditTournamentLogoAsync("next-season", It.IsAny<EditTournamentLogoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(saveResponse);

        var cut = _ctx.Render<TournamentsPage>();
        await cut.Find(".tournament-upcoming-card button.logo-edit-button").ClickAsync();
        await cut.Find(".elm-link-danger").ClickAsync();
        _dataService.UpcomingLoadFails = true;

        // Act
        await cut.Find("button.neba-btn-primary").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Next Season Opener");
    }

    [Fact(DisplayName = "Should display the season description in the header eyebrow")]
    public void Render_ShouldShowSeasonDescription_WhenCurrentSeasonLoaded()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        _dataService.Seasons = [currentSeason];
        _dataService.SeasonData[currentSeason.Label] = [SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System).AddDays(5),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(5))];

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert — description is shown (not raw year)
        cut.Markup.ShouldContain(currentSeason.Description);
    }

    [Fact(DisplayName = "Should default to past tab and render merged season note when year matches merged season")]
    public void Render_ShouldShowPastState_WhenMergedSeasonYearSelected()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var mergedSeason = MakeMergedSeason();

        _dataService.Seasons = [currentSeason, mergedSeason];
        _dataService.SeasonData[currentSeason.Label] = [];
        _dataService.SeasonData[mergedSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(
                id: "merged-past",
                season: mergedSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddYears(-5),
                endDate: NebaTime.Today(TimeProvider.System).AddYears(-5).AddDays(1)) with
            {
                Winners = ["Merged Winner"],
            },
        ];

        // Act — navigate to year=2020 (start year of the merged 2020-21 season)
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        var cut = _ctx.Render<TournamentsPage>();
        nav.NavigateTo(nav.GetUriWithQueryParameter("year", 2020));

        // Assert
        cut.Markup.ShouldContain("Merged Winner");
        cut.Markup.ShouldContain("Combined Season");
        cut.Markup.ShouldNotContain("Next upcoming tournament");
    }

    [Fact(DisplayName = "Should match merged season when year=2021 (end year) is requested")]
    public void Render_ShouldMatchMergedSeason_WhenEndYearOfMergedSeasonRequested()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var mergedSeason = MakeMergedSeason();

        _dataService.Seasons = [currentSeason, mergedSeason];
        _dataService.SeasonData[currentSeason.Label] = [];
        _dataService.SeasonData[mergedSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(
                id: "merged-past",
                season: mergedSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddYears(-5),
                endDate: NebaTime.Today(TimeProvider.System).AddYears(-5)) with
            {
                Winners = ["End Year Winner"],
            },
        ];

        // Act — navigate to year=2021 (end year of 2020-21 merged season)
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        var cut = _ctx.Render<TournamentsPage>();
        nav.NavigateTo(nav.GetUriWithQueryParameter("year", 2021));

        // Assert — still shows the merged season content
        cut.Markup.ShouldContain("End Year Winner");
        cut.Markup.ShouldContain("Combined Season");
    }

    [Fact(DisplayName = "Should redirect to base tournaments route when requested year matches no season")]
    public void Render_ShouldNavigateToBaseRoute_WhenYearMatchesNoSeason()
    {
        // Arrange
        _dataService.Seasons = [MakeSeason(NebaTime.Today(TimeProvider.System).Year)];
        _dataService.SeasonData[MakeSeason(NebaTime.Today(TimeProvider.System).Year).Label] = [];

        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        _ctx.Render<TournamentsPage>();

        // Act
        nav.NavigateTo(nav.GetUriWithQueryParameter("year", 1999));

        // Assert
        nav.Uri.ShouldEndWith("/tournaments");
    }

    [Fact(DisplayName = "Should use next season upcoming event as hero when current season has only past tournaments")]
    public void Render_ShouldUseNextSeasonHero_WhenCurrentSeasonHasNoUpcoming()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var nextSeason = MakeSeason(currentYear + 1);

        _dataService.Seasons = [currentSeason, nextSeason];
        _dataService.SeasonData[currentSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(
                id: "all-past",
                name: "Finished Event",
                season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(-20),
                endDate: NebaTime.Today(TimeProvider.System).AddDays(-19)),
        ];

        _dataService.SeasonData[nextSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(
                id: "next-hero",
                name: "Future Kickoff",
                season: nextSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(35),
                endDate: NebaTime.Today(TimeProvider.System).AddDays(35)),
        ];

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Markup.ShouldContain("Future Kickoff");
        cut.Find(".tournament-hero__title").TextContent.ShouldBe("Future Kickoff");
        _dataService.RequestedSeasons.ShouldBe([currentSeason.Label]);
    }

    [Fact(DisplayName = "Should show a season divider and a second timeline when upcoming tournaments run into next season")]
    public void Render_ShouldShowDividerAndSecondTimeline_WhenUpcomingRunsIntoNextSeason()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var nextSeason = MakeSeason(currentYear + 1);

        _dataService.Seasons = [currentSeason, nextSeason];
        _dataService.SeasonData[currentSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "past", name: "Finished Event", season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(-20), endDate: NebaTime.Today(TimeProvider.System).AddDays(-19)),
            SeasonTournamentViewModelFactory.Create(id: "this-season", name: "Holiday Singles", season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(10), endDate: NebaTime.Today(TimeProvider.System).AddDays(10)),
        ];
        _dataService.SeasonData[nextSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "next-1", name: "Future Kickoff", season: nextSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(40), endDate: NebaTime.Today(TimeProvider.System).AddDays(40)),
        ];

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.FindAll(".tournament-upcoming-card").Count.ShouldBe(2);
        cut.FindAll(".season-divider").Count.ShouldBe(1);
        cut.Find(".season-divider__label").TextContent.ShouldBe(nextSeason.Description);
        cut.FindAll(".season-timeline").Count.ShouldBe(2);
        cut.FindAll(".tournaments-page__timeline-label").Select(e => e.TextContent)
            .ShouldBe([currentSeason.Description, nextSeason.Description]);
        cut.FindAll(".season-timeline__legend-item--completed").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should read as the next season with no divider and one timeline when the current season is finished")]
    public void Render_ShouldShowNoDividerAndOneTimeline_WhenCurrentSeasonIsFinished()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var nextSeason = MakeSeason(currentYear + 1);

        _dataService.Seasons = [currentSeason, nextSeason];
        _dataService.SeasonData[currentSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "past", name: "Finished Event", season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(-20), endDate: NebaTime.Today(TimeProvider.System).AddDays(-19)),
        ];
        _dataService.SeasonData[nextSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "next-1", name: "Future Kickoff", season: nextSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(40), endDate: NebaTime.Today(TimeProvider.System).AddDays(40)),
            SeasonTournamentViewModelFactory.Create(id: "next-2", name: "Winter Doubles", season: nextSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(70), endDate: NebaTime.Today(TimeProvider.System).AddDays(70)),
        ];

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.FindAll(".tournament-upcoming-card").Count.ShouldBe(2);
        cut.FindAll(".season-divider").ShouldBeEmpty();
        cut.FindAll(".season-timeline").Count.ShouldBe(1);
        cut.FindAll(".tournaments-page__timeline-label").ShouldBeEmpty();
        cut.FindAll(".season-timeline__legend-item--completed").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Finished Event");
    }

    [Fact(DisplayName = "Should show no divider and one timeline when no later season has tournaments")]
    public void Render_ShouldShowNoDividerAndOneTimeline_WhenNoLaterSeasonHasTournaments()
    {
        // Arrange
        var currentSeason = MakeSeason(NebaTime.Today(TimeProvider.System).Year);
        _dataService.Seasons = [currentSeason, MakeSeason(NebaTime.Today(TimeProvider.System).Year + 1)];
        _dataService.SeasonData[currentSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "this-season", season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(10), endDate: NebaTime.Today(TimeProvider.System).AddDays(10)),
        ];

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.FindAll(".season-divider").ShouldBeEmpty();
        cut.FindAll(".season-timeline").Count.ShouldBe(1);
        cut.FindAll(".season-timeline__legend-item--completed").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should fall back to the current season's upcoming tournaments when the upcoming list fails to load")]
    public void Render_ShouldFallBackToCurrentSeason_WhenUpcomingListFails()
    {
        // Arrange
        var currentSeason = MakeSeason(NebaTime.Today(TimeProvider.System).Year);
        _dataService.Seasons = [currentSeason];
        _dataService.UpcomingLoadFails = true;
        _dataService.SeasonData[currentSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "this-season", name: "Holiday Singles", season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(10), endDate: NebaTime.Today(TimeProvider.System).AddDays(10)),
        ];

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Markup.ShouldContain("Holiday Singles");
        cut.FindAll(".tournament-upcoming-card").Count.ShouldBe(1);
        cut.FindAll(".season-divider").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Tournament data is currently unavailable.");
    }

    [Fact(DisplayName = "Should keep the next season divider when a search hides every current season tournament")]
    public async Task Search_ShouldKeepNextSeasonDivider_WhenSearchHidesCurrentSeasonTournaments()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);
        var nextSeason = MakeSeason(currentYear + 1);

        _dataService.Seasons = [currentSeason, nextSeason];
        _dataService.SeasonData[currentSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "this-season", name: "Holiday Singles", season: currentSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(10), endDate: NebaTime.Today(TimeProvider.System).AddDays(10)),
        ];
        _dataService.SeasonData[nextSeason.Label] =
        [
            SeasonTournamentViewModelFactory.Create(id: "next-1", name: "Future Kickoff", season: nextSeason.Label,
                startDate: NebaTime.Today(TimeProvider.System).AddDays(40), endDate: NebaTime.Today(TimeProvider.System).AddDays(40)),
        ];

        var cut = _ctx.Render<TournamentsPage>();

        // Act
        await cut.Find("input.tournament-filter-bar__search").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Kickoff" });

        // Assert
        cut.FindAll(".tournament-upcoming-card").Count.ShouldBe(1);
        cut.FindAll(".season-divider").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should show no-seasons message when season list is empty")]
    public void Render_ShouldShowNoSeasonsNotice_WhenSeasonListIsEmpty()
    {
        // Arrange — Seasons defaults to []; the page receives an empty list

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Markup.ShouldContain("No seasons are currently available.");
    }

    [Fact(DisplayName = "Should show empty state when season has no tournaments")]
    public void Render_ShouldShowEmptyState_WhenSeasonHasNoTournaments()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year;
        var currentSeason = MakeSeason(currentYear);

        _dataService.Seasons = [currentSeason];
        _dataService.UnavailableSeasonLabels.Add(currentSeason.Label);

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Markup.ShouldContain("No upcoming tournaments are scheduled for this season.");
    }

    // ── Series Finales ─────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show an upcoming Finale in date order with the tournaments")]
    public void Render_ShouldShowUpcomingFinaleInDateOrder()
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament();
        SetupFinales(FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(5), season.Id));

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        var cards = cut.FindAll(".tournament-upcoming-card, .series-finale-card");
        cards.Count.ShouldBe(2);
        cards[0].ClassList.ShouldContain("series-finale-card");
        cards[1].ClassList.ShouldContain("tournament-upcoming-card");
    }

    [Fact(DisplayName = "Should treat a Finale today as upcoming")]
    public void Render_ShouldTreatFinaleTodayAsUpcoming()
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament();
        SetupFinales(FinaleOn(NebaTime.Today(TimeProvider.System), season.Id));

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.FindAll(".series-finale-card").Count.ShouldBe(1);
        cut.Find(".series-finale-card").ClassList.ShouldNotContain("series-finale-card--past");
    }

    [Fact(DisplayName = "Should not show yesterday's Finale on the Upcoming tab")]
    public void Render_ShouldHideYesterdaysFinaleFromUpcoming()
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament();
        SetupFinales(FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(-1), season.Id));

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.FindAll(".series-finale-card").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show a past Finale of the selected season on the Past tab")]
    public async Task PastTab_ShouldShowPastFinaleOfSelectedSeason()
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament();
        var otherSeason = MakeSeason(NebaTime.Today(TimeProvider.System).Year - 1);
        _dataService.Seasons = [season, otherSeason];
        SetupFinales(
            FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(-2), season.Id, "Current Series"),
            FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(-400), otherSeason.Id, "Old Series"));
        var cut = _ctx.Render<TournamentsPage>();

        // Act
        await cut.FindAll("button[role=tab]")[1].ClickAsync();

        // Assert
        var cards = cut.FindAll(".series-finale-card");
        cards.Count.ShouldBe(1);
        cards[0].TextContent.ShouldContain("Current Series Finale");
        cards[0].ClassList.ShouldContain("series-finale-card--past");
    }

    [Fact(DisplayName = "Should still show the tournaments when the Finale call fails")]
    public void Render_ShouldShowTournaments_WhenFinaleCallFails()
    {
        // Arrange
        ArrangeCurrentSeasonWithTournament();
        _seriesApi.Setup(x => x.ListSeriesFinalesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("boom"));

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.FindAll(".tournament-upcoming-card, .tournament-hero").ShouldNotBeEmpty();
        cut.FindAll(".series-finale-card").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should hide Finales under a format filter and show them again under All")]
    public async Task FormatFilter_ShouldHideFinales()
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament();
        SetupFinales(FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(5), season.Id));
        var cut = _ctx.Render<TournamentsPage>();

        // Act
        await cut.FindAll(".tournament-filter-bar__type-filter button").First(b => b.TextContent == "Doubles").ClickAsync();
        var hidden = cut.FindAll(".series-finale-card").Count;
        await cut.FindAll(".tournament-filter-bar__type-filter button").First(b => b.TextContent == "All").ClickAsync();

        // Assert
        hidden.ShouldBe(0);
        cut.FindAll(".series-finale-card").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "Should match a Finale by its title, Series name or host in the search box")]
    [InlineData("Memorial Series Finale")]
    [InlineData("Vincent Hall")]
    [InlineData("Callahan")]
    public async Task Search_ShouldMatchFinale(string term)
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament();
        SetupFinales(FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(5), season.Id, center: "Callahan's Bowl-O-Rama"));
        var cut = _ctx.Render<TournamentsPage>();

        // Act
        await cut.Find("input.tournament-filter-bar__search")
            .InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = term });

        // Assert
        cut.FindAll(".series-finale-card").Count.ShouldBe(1);
        cut.FindAll(".tournament-upcoming-card").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should leave the hero on the next tournament even when a Finale comes first")]
    public void Render_ShouldIgnoreFinaleForHero()
    {
        // Arrange
        var season = ArrangeCurrentSeasonWithTournament("Spring Classic");
        SetupFinales(FinaleOn(NebaTime.Today(TimeProvider.System).AddDays(2), season.Id));

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Find(".tournament-hero").TextContent.ShouldContain("Spring Classic");
        cut.Find(".tournament-hero").TextContent.ShouldNotContain("Finale");
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should keep a Finale upcoming on the Eastern date while UTC is already tomorrow")]
    public void Render_ShouldTreatFinaleAsUpcoming_WhenUtcIsAlreadyTomorrow()
    {
        // Arrange
        _ctx.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero)));
        var season = MakeSeason(2026);
        _dataService.Seasons = [season];
        _dataService.SeasonData[season.Label] = [];
        SetupFinales(FinaleOn(new DateOnly(2026, 12, 31), season.Id));

        // Act
        var cut = _ctx.Render<TournamentsPage>();

        // Assert
        cut.Find(".series-finale-card").ClassList.ShouldNotContain("series-finale-card--past");
    }

    private static SeasonViewModel MakeSeason(int year) => SeasonViewModelFactory.Create(
        id: $"01JBMS0000000000000000{year % 100:D4}",
        description: $"{year} Season",
        startDate: new DateOnly(year, 1, 1),
        endDate: new DateOnly(year, 12, 31));

    private static SeasonViewModel MakeMergedSeason() => SeasonViewModelFactory.Create(
        id: "01JBMS00000000000000FF00",
        description: "2020-21 Season",
        startDate: new DateOnly(2020, 1, 1),
        endDate: new DateOnly(2021, 12, 31));

    // ── Fake service ───────────────────────────────────────────────────────

    private sealed class FakeTournamentDataService : ITournamentApiService
    {
        Task<ErrorOr<EligibleBowlersViewModel>>
            ITournamentApiService.GetEligibleBowlersAsync(string tournamentId, CancellationToken ct)
            => throw new NotSupportedException();

        public List<SeasonViewModel>? Seasons { get; set; } = [];

        public Dictionary<string, List<SeasonTournamentViewModel>> SeasonData { get; } =
            [with(StringComparer.Ordinal)];

        public int? FailTournamentLoadsAfter { get; set; }

        private int _tournamentLoadCount;

        public HashSet<string> UnavailableSeasonLabels { get; } = [with(StringComparer.Ordinal)];

        public List<string> RequestedSeasons { get; } = [];

        public bool UpcomingLoadFails { get; set; }

        Task<ErrorOr<List<SeasonTournamentViewModel>>> ITournamentApiService.GetUpcomingTournamentsAsync(
            IReadOnlyCollection<SeasonViewModel> seasons, CancellationToken ct)
        {
            if (ct.IsCancellationRequested)
            {
                return Task.FromCanceled<ErrorOr<List<SeasonTournamentViewModel>>>(ct);
            }

            if (UpcomingLoadFails)
            {
                return Task.FromResult<ErrorOr<List<SeasonTournamentViewModel>>>(
                    Error.Failure("Tournaments.Unavailable", "Upcoming tournaments unavailable."));
            }

            // Like the API: every tournament that has not ended, across seasons, in start-date order.
            List<SeasonTournamentViewModel> upcoming =
            [
                .. SeasonData.Values.SelectMany(tournaments => tournaments)
                    .Where(t => !t.IsPast)
                    .OrderBy(t => t.StartDate)
            ];
            return Task.FromResult<ErrorOr<List<SeasonTournamentViewModel>>>(upcoming);
        }

        Task<ErrorOr<List<SeasonViewModel>>> ITournamentApiService.GetSeasonsAsync(CancellationToken ct)
        {
            if (ct.IsCancellationRequested)
            {
                return Task.FromCanceled<ErrorOr<List<SeasonViewModel>>>(ct);
            }

            return Seasons is null
                ? Task.FromResult<ErrorOr<List<SeasonViewModel>>>(Error.Failure("Seasons.Unavailable", "Seasons unavailable."))
                : Task.FromResult<ErrorOr<List<SeasonViewModel>>>(Seasons);
        }

        Task<ErrorOr<List<SeasonTournamentViewModel>>> ITournamentApiService.GetTournamentsForSeasonAsync(
            SeasonViewModel season, CancellationToken ct)
        {
            if (ct.IsCancellationRequested)
            {
                return Task.FromCanceled<ErrorOr<List<SeasonTournamentViewModel>>>(ct);
            }

            RequestedSeasons.Add(season.Label);
            if (FailTournamentLoadsAfter is { } failAfter && ++_tournamentLoadCount > failAfter)
            {
                return Task.FromResult<ErrorOr<List<SeasonTournamentViewModel>>>(
                    Error.Failure("Tournaments.Unavailable", "Tournaments unavailable."));
            }

            if (UnavailableSeasonLabels.Contains(season.Label))
            {
                return Task.FromResult<ErrorOr<List<SeasonTournamentViewModel>>>(new List<SeasonTournamentViewModel>());
            }

            List<SeasonTournamentViewModel> result = SeasonData.TryGetValue(season.Label, out var data) ? data : [];
            return Task.FromResult<ErrorOr<List<SeasonTournamentViewModel>>>(result);
        }

        Task<ErrorOr<(IReadOnlyCollection<BowlerTitleSummaryViewModel> Summaries, IReadOnlyCollection<TitlesByYearViewModel> Years)>> ITournamentApiService.GetChampionsDataAsync(CancellationToken ct) =>
            Task.FromResult<ErrorOr<(IReadOnlyCollection<BowlerTitleSummaryViewModel>, IReadOnlyCollection<TitlesByYearViewModel>)>>(([], []));
    }
}