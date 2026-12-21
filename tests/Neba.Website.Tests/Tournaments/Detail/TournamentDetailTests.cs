using Bunit;
using Bunit.TestDoubles;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Sponsors;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Documents;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;
using Neba.Website.Server.Tournaments;
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Portal;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Detail.TournamentDetail")]
public sealed class TournamentDetailTests : IDisposable
{
    private readonly BunitContext _ctx;
    private readonly Mock<ITournamentsApi> _mockApi;
    private readonly Mock<ISponsorsApi> _mockSponsorsApi;
    private readonly Mock<IRulesSectionService> _mockRulesSectionService;
    private readonly Mock<IClientTimeZoneService> _mockClientTimeZoneService;
    private readonly Mock<ITournamentApiService> _mockTournamentService;
    private readonly BunitAuthorizationContext _authContext;
    private readonly ToastService _toastService;

    public TournamentDetailTests()
    {
        _mockApi = new Mock<ITournamentsApi>(MockBehavior.Strict);
        _mockSponsorsApi = new Mock<ISponsorsApi>(MockBehavior.Strict);
        _mockRulesSectionService = new Mock<IRulesSectionService>(MockBehavior.Strict);
        _mockClientTimeZoneService = new Mock<IClientTimeZoneService>(MockBehavior.Strict);
        _mockTournamentService = new Mock<ITournamentApiService>(MockBehavior.Strict);

        var mockStopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        mockStopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        mockStopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        _authContext = _ctx.AddAuthorization();
        _authContext.SetNotAuthorized();

        _toastService = new ToastService();

        _ctx.Services.AddSingleton(_mockApi.Object);
        _ctx.Services.AddSingleton(_mockSponsorsApi.Object);
        _ctx.Services.AddSingleton(_mockRulesSectionService.Object);
        _ctx.Services.AddSingleton(_mockClientTimeZoneService.Object);
        _ctx.Services.AddSingleton(_mockTournamentService.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(mockStopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    // ── Loading state ────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show loading spinner while API is pending")]
    public void Render_ShouldShowLoadingSpinner_WhileLoading()
    {
        // Arrange
        _mockApi
            .Setup(x => x.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<IApiResponse<TournamentDetailResponse>>().Task);

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("neba-spinner");
    }

    // ── Initialization ───────────────────────────────────────────────────────

    [Fact(DisplayName = "Should call GetTournamentAsync with the Id parameter")]
    public void OnInit_ShouldCallApiWithId()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId));

        // Act
        _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        _mockApi.Verify(
            x => x.GetTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── Navigation on error ──────────────────────────────────────────────────

    [Fact(DisplayName = "Should navigate to /not-found when API call fails")]
    public void OnInit_ShouldNavigateToNotFound_WhenApiFails()
    {
        // Arrange
        SetupFailureResponse(System.Net.HttpStatusCode.NotFound);

        // Act
        _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.Uri.ShouldEndWith("/not-found");
    }

    // ── Rules link ───────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show the rules button for a scheduled tournament whose type has a rule section")]
    public void Render_ShouldShowRulesLink_WhenScheduledInvitational()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Scheduled, tournamentType: TournamentType.Invitational));
        SetupEligibleBowlers();

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find("button.td-rules-link").TextContent.ShouldContain("Invitational rules");
    }

    [Fact(DisplayName = "Should not show the rules button for a completed tournament")]
    public void Render_ShouldNotShowRulesLink_WhenCompleted()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Completed, tournamentType: TournamentType.Invitational));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll("button.td-rules-link").ShouldBeEmpty();
    }

    // ── Team eligibility link and defending champions ───────────────────────

    [Fact(DisplayName = "Should show the team eligibility link and defending champions for a scheduled doubles tournament")]
    public void Render_ShouldShowEligibilityLinkAndDefendingChampions_WhenScheduledDoubles()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Scheduled,
            tournamentType: TournamentType.Doubles,
            teamSize: 2,
            defendingChampions: [DefendingTeamResponseFactory.Create(champions: ["Dave Smith", "Dana Jones"])]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var link = cut.Find("a.td-team-link");
        link.GetAttribute("href").ShouldBe("/tournaments/" + TournamentDetailResponseFactory.ValidId + "/team-eligibility");
        link.TextContent.ShouldContain("Check team eligibility");
        cut.Find(".defending--panel .defending__names").TextContent.ShouldBe("Dave Smith / Dana Jones");
    }

    [Fact(DisplayName = "Should put the rules card and the team eligibility card in a row under the hero, not inside it")]
    public void Render_ShouldPutHelpCardsUnderTheHero()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Scheduled, tournamentType: TournamentType.Doubles, teamSize: 2));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-hero .td-team-link, .td-hero .td-rules-link").ShouldBeEmpty();
        var cards = cut.Find(".td-help-cards");
        cards.QuerySelector(".td-rules-link")!.TextContent.ShouldContain("Doubles rules");
        cards.QuerySelector(".td-team-link")!.TextContent.ShouldContain("Pick your two bowlers");
    }

    [Theory(DisplayName = "Should not show the team eligibility link or defending champions once the tournament is no longer scheduled")]
    [InlineData("Completed", TestDisplayName = "Completed")]
    [InlineData("Truncated", TestDisplayName = "Truncated")]
    [InlineData("Cancelled", TestDisplayName = "Cancelled")]
    public void Render_ShouldHideEligibilityLinkAndDefendingChampions_WhenNotScheduled(string statusName)
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.FromName(statusName),
            tournamentType: TournamentType.Doubles,
            teamSize: 2,
            defendingChampions: [DefendingTeamResponseFactory.Create()]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll("a.td-team-link").ShouldBeEmpty();
        cut.FindAll(".defending").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not show the team eligibility link for a singles tournament")]
    public void Render_ShouldNotShowEligibilityLink_WhenSingles()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Scheduled, tournamentType: TournamentType.Singles, teamSize: 1));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll("a.td-team-link").ShouldBeEmpty();
    }

    // ── Page title ───────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render page title with tournament name")]
    public void Render_ShouldRenderPageTitle_WithTournamentName()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(name: "Spring Open"));

        // Act
        _ = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        var headOutlet = _ctx.Render<HeadOutlet>();

        // Assert
        headOutlet.Find("title").TextContent.ShouldBe("Spring Open - BowlNEBA");
    }

    // ── Header ───────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render tournament name in h1")]
    public void Render_ShouldRenderTournamentName_InHeading()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(name: "Winter Classic"));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find("h1").TextContent.ShouldContain("Winter Classic");
    }

    [Fact(DisplayName = "Should render tournament type chip")]
    public void Render_ShouldRenderTournamentTypeChip()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            tournamentType: TournamentType.Doubles));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Doubles");
    }

    [Fact(DisplayName = "Should render bowling center location when host is set")]
    public void Render_ShouldRenderLocation_WhenHostSet()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create(
                name: "Striker Lanes", city: "Manchester", state: "NH")));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Striker Lanes");
        cut.Markup.ShouldContain("Manchester");
    }

    [Fact(DisplayName = "Should not render location when no bowling center is assigned")]
    public void Render_ShouldNotRenderLocation_WhenNoBowlingCenter()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(bowlingCenter: null));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-hero__eyebrow").TextContent.ShouldNotContain("Lanes");
    }

    [Fact(DisplayName = "Should render pattern length category chip when set")]
    public void Render_ShouldRenderPatternLengthChip_WhenSet()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(patternLengthCategory: "Medium"));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Medium");
    }

    [Fact(DisplayName = "Should not render pattern length chip when null")]
    public void Render_ShouldNotRenderPatternLengthChip_WhenNull()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(patternLengthCategory: null));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-hero__chips .type-pill").Count.ShouldBe(1);
        cut.FindAll(".td-hero__chips .td-hero__chip").Count.ShouldBe(0);
    }

    // ── Champion bar ─────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render champion bar when winners are present and the tournament is title eligible")]
    public void Render_ShouldRenderChampionBar_WhenWinnersPresentAndTitleEligible()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
titleEligible: true, winners: ["Alex Example", "Jamie Sample"]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".tournament-detail__champion-bar").TextContent.ShouldContain("Alex Example / Jamie Sample");
    }

    [Theory(DisplayName = "Should label the hero champion pill singular or plural by winner count")]
    [InlineData(1, "Tournament champion: Alex Example", TestDisplayName = "One winner")]
    [InlineData(2, "Tournament champions: Alex Example / Jamie Sample", TestDisplayName = "Two winners")]
    public void Render_ShouldPluralizeChampionPillLabel_ByWinnerCount(int winnerCount, string expected)
    {
        // Arrange
        string[] winners = ["Alex Example", "Jamie Sample"];
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: DateOnly.FromDateTime(DateTime.Today).AddDays(-30), status: TournamentStatus.Completed, titleEligible: true, winners: winners[..winnerCount]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-hero__champion-pill").GetAttribute("aria-label").ShouldBe(expected);
    }

    [Fact(DisplayName = "Should not render champion bar when no winners")]
    public void Render_ShouldNotRenderChampionBar_WhenNoWinners()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(titleEligible: true, winners: []));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".tournament-detail__champion-bar").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not render champion bar when winners are present but the tournament is not title eligible")]
    public void Render_ShouldNotRenderChampionBar_WhenNotTitleEligible()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
status: TournamentStatus.Truncated, titleEligible: false, winners: ["Alex Example"]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".tournament-detail__champion-bar").ShouldBeEmpty();
        cut.FindAll(".td-hero__champion-pill").ShouldBeEmpty();
    }

    // ── Info card (upcoming) ─────────────────────────────────────────────────

    [Fact(DisplayName = "Should render info card with price and register link for upcoming tournament")]
    public void Render_ShouldRenderInfoCard_ForUpcomingTournament()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: futureDate,
            endDate: futureDate,
            entryFee: 95m,
            registrationUrl: new Uri("https://bowlneba.com/register"),
            addedMoney: 1500m));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-rail-card").Count.ShouldBe(1);
        cut.Markup.ShouldContain("$95");
        cut.Markup.ShouldContain("$1,500");
        cut.Markup.ShouldContain("Register");
    }

    [Fact(DisplayName = "Should not render info card for past tournament")]
    public void Render_ShouldNotRenderInfoCard_ForPastTournament()
    {
        // Arrange
        var pastDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: pastDate,
            endDate: pastDate));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-rail-card").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not render register button when registration URL is absent")]
    public void Render_ShouldNotRenderRegisterButton_WhenNoRegistrationUrl()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: futureDate,
            endDate: futureDate,
            registrationUrl: null));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("Register");
    }

    // ── Added money breakdown ────────────────────────────────────────────────

    [Fact(DisplayName = "Should render the added money breakdown in the rail for an upcoming tournament")]
    public void Render_ShouldRenderBreakdownInRail_ForUpcomingTournament()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: futureDate,
            endDate: futureDate,
            addedMoney: 2500m,
            nebaAddedMoney: 100m,
            sponsors:
            [
                TournamentDetailSponsorResponseFactory.Create(name: "Sponsor B", sponsorshipAmount: 700m),
                TournamentDetailSponsorResponseFactory.Create(name: "Sponsor A", sponsorshipAmount: 1000m),
                TournamentDetailSponsorResponseFactory.Create(name: "Sponsor C", sponsorshipAmount: 700m)
            ]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var lines = cut.FindAll(".td-rail-card .tamb__line").Select(l => l.TextContent.Trim()).ToArray();
        lines.Length.ShouldBe(4);
        lines[0].ShouldContain("Sponsor A");
        lines[0].ShouldContain("$1,000");
        lines[1].ShouldContain("Sponsor B");
        lines[2].ShouldContain("Sponsor C");
        lines[3].ShouldContain("NEBA");
        lines[3].ShouldContain("$100");
    }

    [Fact(DisplayName = "Should render an added money rail card with the breakdown for a past tournament")]
    public void Render_ShouldRenderBreakdownCard_ForPastTournament()
    {
        // Arrange
        var pastDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: pastDate,
            endDate: pastDate,
            addedMoney: 1000m,
            sponsors:
            [
                TournamentDetailSponsorResponseFactory.Create(name: "Presenting Co", titleSponsor: true, sponsorshipAmount: 0m),
                TournamentDetailSponsorResponseFactory.Create(name: "Sponsor A", sponsorshipAmount: 1000m)
            ]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-rail-card").Count.ShouldBe(1);
        var lines = cut.FindAll(".td-rail-card .tamb__line");
        lines.Count.ShouldBe(1);
        lines[0].TextContent.ShouldContain("Sponsor A");
        cut.FindAll(".td-rail-card .tamb").ShouldNotBeEmpty();
        cut.Find(".td-rail-card").TextContent.ShouldNotContain("Presenting Co");
        cut.Markup.ShouldContain("Presented by");
    }

    [Fact(DisplayName = "Should render no breakdown when the tournament has no added money")]
    public void Render_ShouldRenderNoBreakdown_WhenNoAddedMoney()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(startDate: futureDate, endDate: futureDate));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".tamb").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Added money");
    }

    [Fact(DisplayName = "Should render the total only when no sponsor or NEBA money is attributed")]
    public void Render_ShouldRenderTotalOnly_WhenNoLinesAttributed()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: futureDate,
            endDate: futureDate,
            addedMoney: 1000m));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("$1,000");
        cut.FindAll(".tamb").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not render the old sponsor money and NEBA added money sub-lines in the hero")]
    public void Render_ShouldNotRenderOldSubLines_InHero()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: futureDate,
            endDate: futureDate,
            addedMoney: 1300m,
            nebaAddedMoney: 300m,
            sponsors: [TournamentDetailSponsorResponseFactory.Create(sponsorshipAmount: 1000m)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("sponsor money");
        cut.Markup.ShouldNotContain("NEBA added money");
    }

    // ── Entry count ──────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render entry count when present")]
    public void Render_ShouldRenderEntryCount_WhenPresent()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(entryCount: 64));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-rail-entries__value").TextContent.ShouldContain("64");
    }

    [Fact(DisplayName = "Should not render entry count when null")]
    public void Render_ShouldNotRenderEntryCount_WhenNull()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(entryCount: null));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-rail-entries").ShouldBeEmpty();
    }

    // ── Oil patterns ─────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render oil patterns section when patterns are present")]
    public void Render_ShouldRenderOilPatterns_WhenPresent()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatterns: [
                TournamentDetailOilPatternResponseFactory.Create(name: "Kegel Broadway", length: 40, rounds: ["Qualifying", "Finals"]),
                TournamentDetailOilPatternResponseFactory.Create(name: "Kegel Crown", length: 39, rounds: ["Match Play"])]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Oil Pattern");
        cut.Markup.ShouldContain("Kegel Broadway · 40 ft");
        cut.Markup.ShouldContain("Qualifying, Finals");
    }

    [Theory(DisplayName = "Should render long dot class when pattern length is 43 or greater")]
    [InlineData(43)]
    [InlineData(44)]
    [InlineData(50)]
    public void Render_ShouldRenderLongDotClass_WhenLengthIsFortyThreeOrGreater(int length)
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create(length: length)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-pattern-card__dot--long").ShouldNotBeNull();
        cut.FindAll(".td-pattern-card__dot--medium").ShouldBeEmpty();
        cut.FindAll(".td-pattern-card__dot--short").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should render medium dot class when pattern length is between 38 and 42 inclusive")]
    [InlineData(38)]
    [InlineData(40)]
    [InlineData(42)]
    public void Render_ShouldRenderMediumDotClass_WhenLengthIsBetweenThirtyEightAndFortyTwo(int length)
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create(length: length)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-pattern-card__dot--medium").ShouldNotBeNull();
        cut.FindAll(".td-pattern-card__dot--long").ShouldBeEmpty();
        cut.FindAll(".td-pattern-card__dot--short").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should render short dot class when pattern length is 37 or less")]
    [InlineData(37)]
    [InlineData(35)]
    [InlineData(30)]
    public void Render_ShouldRenderShortDotClass_WhenLengthIsThirtySevenOrLess(int length)
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create(length: length)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-pattern-card__dot--short").ShouldNotBeNull();
        cut.FindAll(".td-pattern-card__dot--long").ShouldBeEmpty();
        cut.FindAll(".td-pattern-card__dot--medium").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not render oil patterns section when no patterns")]
    public void Render_ShouldNotRenderOilPatterns_WhenEmpty()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(oilPatterns: []));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("Oil Patterns");
    }

    [Fact(DisplayName = "Should render pending reveal note and full pattern detail when reveal date is set and full pattern info is present")]
    public void Render_ShouldShowPendingRevealNoteAndFullPatternDetail_WhenRevealDateSetAndFullPatternInfoPresent()
    {
        // Arrange — shape the API returns to a caller holding the tournament management permission pre-reveal.
        var revealUtc = DateTimeOffset.UtcNow.AddDays(7);
        var revealLocal = revealUtc.ToOffset(TimeSpan.FromHours(-5));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatternRevealDateTime: revealUtc,
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create()]));
        _mockClientTimeZoneService.Setup(s => s.ToLocalAsync(revealUtc)).ReturnsAsync(revealLocal).Verifiable();

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Full details reveal to the public on");
        cut.Markup.ShouldContain("mL · ratio");
        _mockClientTimeZoneService.VerifyAll();
    }

    [Fact(DisplayName = "Should render only the category chip for an anonymous caller before the reveal date")]
    public void Render_ShouldShowCategoryChipOnly_WhenAnonymousBeforeReveal()
    {
        // Arrange — anonymous, pre-reveal shape: no OilPatternRevealDateTime, no OilPatterns, categories present.
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            patternLengthCategory: "Medium",
            patternRatioCategory: "Even",
            oilPatterns: []));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Medium");
        cut.Markup.ShouldContain("Even");
        cut.FindAll(".td-pattern-card").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("td-reveal-note");
    }

    [Fact(DisplayName = "Should render the revealed note once the reveal date has passed")]
    public void Render_ShouldShowRevealedNote_WhenRevealDateHasPassed()
    {
        // Arrange
        var revealUtc = DateTimeOffset.UtcNow.AddDays(-1);
        var revealLocal = revealUtc.ToOffset(TimeSpan.FromHours(-5));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatternRevealDateTime: revealUtc,
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create()]));
        _mockClientTimeZoneService.Setup(s => s.ToLocalAsync(revealUtc)).ReturnsAsync(revealLocal).Verifiable();

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Revealed to the public");
        _mockClientTimeZoneService.VerifyAll();
    }

    [Fact(DisplayName = "Should not call the client time zone service when no reveal date is set")]
    public void Render_ShouldNotCallClientTimeZoneService_WhenNoRevealDateIsSet()
    {
        // Arrange — Strict mock with no setup: an unexpected call fails the test.
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            oilPatternRevealDateTime: null,
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create()]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("td-reveal-note");
    }

    // ── Sponsors ─────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render the tournament's own logo image when a logo URL is present")]
    public void Render_ShouldRenderHeroLogoImage_WhenLogoUrlPresent()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            logoUrl: new Uri("https://cdn.example.com/tournament-logo.png")));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-hero__logo-img").GetAttribute("src").ShouldBe("https://cdn.example.com/tournament-logo.png");
    }

    [Fact(DisplayName = "Should render the format-specific default logo image when no logo URL is present")]
    public void Render_ShouldRenderHeroDefaultLogoImage_WhenNoLogoUrl()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
tournamentType: TournamentType.Doubles, logoUrl: null));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-hero__logo-img").GetAttribute("src").ShouldBe("/images/neba-doubles.jpg");
    }

    [Fact(DisplayName = "Should render sponsors section linking to sponsor detail pages")]
    public void Render_ShouldRenderSponsors_WithDetailLinks()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            sponsors: [TournamentDetailSponsorResponseFactory.Create(
                name: "Acme Corp", slug: "acme-corp")]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Sponsors");
        cut.Markup.ShouldContain("/sponsors/acme-corp");
    }

    [Fact(DisplayName = "Should render sponsor logo image and name when logo URL is present")]
    public void Render_ShouldRenderSponsorLogoAndName_WhenLogoUrlPresent()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            sponsors: [TournamentDetailSponsorResponseFactory.Create(
                name: "Acme Corp",
                logoUrl: new Uri("https://cdn.example.com/acme-logo.png"))]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var logo = cut.Find(".td-rail-sponsor-card__logo");
        logo.GetAttribute("src").ShouldBe("https://cdn.example.com/acme-logo.png");
        logo.GetAttribute("alt").ShouldBe(string.Empty);
        cut.Find(".td-rail-sponsor-card__name").TextContent.ShouldBe("Acme Corp");
    }

    [Fact(DisplayName = "Should render sponsor name text when no logo URL")]
    public void Render_ShouldRenderSponsorName_WhenNoLogoUrl()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            sponsors: [TournamentDetailSponsorResponseFactory.Create(
                name: "Acme Corp", logoUrl: null)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-rail-sponsor-card__name").TextContent.ShouldBe("Acme Corp");
    }

    [Fact(DisplayName = "Should not render sponsors section when no sponsors")]
    public void Render_ShouldNotRenderSponsors_WhenEmpty()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(sponsors: []));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-rail-sponsors").ShouldBeEmpty();
    }

    // ── Results ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render results section with main cut bowler name")]
    public void Render_ShouldRenderResults_WithMainCutBowlerName()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            results: [TournamentResultResponseFactory.Create(
                bowlerName: "Jane Smith", place: 1, sideCutName: null)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Results");
        cut.Markup.ShouldContain("Jane Smith");
    }

    [Fact(DisplayName = "Should render side cut sections grouped by name")]
    public void Render_ShouldRenderSideCutSections_GroupedByName()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            results:
            [
                TournamentResultResponseFactory.Create(bowlerName: "Jane Smith", sideCutName: "Senior"),
                TournamentResultResponseFactory.Create(bowlerName: "Bob Jones", sideCutName: "Senior"),
            ]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".tournament-detail__cut-section").Count.ShouldBe(1);
        cut.Find(".tournament-detail__cut-title").TextContent.Trim().ShouldBe("Senior");
        cut.Markup.ShouldContain("Jane Smith");
        cut.Markup.ShouldContain("Bob Jones");
    }

    [Fact(DisplayName = "Should show no-results message for past tournament without results")]
    public void Render_ShouldShowNoResultsMessage_WhenPastTournamentHasNoResults()
    {
        // Arrange
        var pastDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: pastDate,
            endDate: pastDate,
            results: []));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".tournament-detail__no-results").TextContent.ShouldContain("Results are not yet available");
    }

    [Fact(DisplayName = "Should not show no-results message for upcoming tournament without results")]
    public void Render_ShouldNotShowNoResultsMessage_WhenUpcomingTournamentHasNoResults()
    {
        // Arrange
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            startDate: futureDate,
            endDate: futureDate,
            results: []));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".tournament-detail__no-results").ShouldBeEmpty();
    }

    // ── Manage Sponsors panel ────────────────────────────────────────────────

    [Fact(DisplayName = "Should not render Manage Sponsors panel when caller lacks permission")]
    public void Render_ShouldNotRenderManageSponsorsPanel_WhenNotAuthorized()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("Manage Sponsors");
    }

    [Fact(DisplayName = "Should render Manage Sponsors panel when caller has permission")]
    public void Render_ShouldRenderManageSponsorsPanel_WhenAuthorized()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentSponsors.PolicyName);

        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            sponsors: [TournamentDetailSponsorResponseFactory.Create(
                name: "Acme Corp", titleSponsor: true, sponsorshipAmount: 2500m)]));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldContain("Manage Sponsors");
        cut.Markup.ShouldContain("Title Sponsor");
        cut.Markup.ShouldContain("$2,500");
    }

    [Fact(DisplayName = "Should send the new amount for the sponsor and reload the tournament when an edited amount is saved")]
    public async Task EditSponsorAmount_ShouldCallApiAndReload_WhenAmountSaved()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentSponsors.PolicyName);

        var sponsor = TournamentDetailSponsorResponseFactory.Create(name: "Acme Corp", sponsorshipAmount: 2500m);
        SetupSuccessResponseSequence(
            TournamentDetailResponseFactory.Create(sponsors: [sponsor]),
            TournamentDetailResponseFactory.Create(sponsors: [sponsor]));

        Neba.Api.Contracts.Tournaments.EditTournamentSponsorAmount.EditTournamentSponsorAmountRequest? captured = null;
        using var editResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.EditTournamentSponsorAmountAsync(
                TournamentDetailResponseFactory.ValidId,
                sponsor.SponsorId,
                It.IsAny<Neba.Api.Contracts.Tournaments.EditTournamentSponsorAmount.EditTournamentSponsorAmountRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, Neba.Api.Contracts.Tournaments.EditTournamentSponsorAmount.EditTournamentSponsorAmountRequest, CancellationToken>((_, _, r, _) => captured = r)
            .ReturnsAsync(editResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        await cut.Find("button[aria-label^='Edit added money for Acme Corp']").ClickAsync();
        await cut.Find("#sponsor-edit-amount").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "750" });

        // Act
        await cut.Find(".mts-modal-actions button.neba-btn-primary").ClickAsync();

        // Assert
        captured.ShouldNotBeNull();
        captured.Id.ShouldBe(TournamentDetailResponseFactory.ValidId);
        captured.SponsorId.ShouldBe(sponsor.SponsorId);
        captured.Sponsor.SponsorshipAmount.ShouldBe(750m);
        _mockApi.Verify(
            x => x.GetTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    // ── Edit logo ────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should not render the edit-logo button when caller lacks the policy")]
    public void Render_ShouldNotRenderEditLogoButton_WhenNotAuthorized()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll("button.logo-edit-button").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should open the edit-logo modal when an authorized caller clicks the edit-logo button")]
    public async Task EditLogo_ShouldOpenModal_WhenAuthorizedCallerClicksButton()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.EditTournamentLogo.PolicyName);
        _ctx.JSInterop.SetupModule("./Components/FileUpload.razor.js")
            .Setup<string?[]>("getPreviewUrls", _ => true).SetResult([]);

        SetupSuccessResponse(TournamentDetailResponseFactory.Create(name: "Spring Open"));

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        await cut.Find("button.logo-edit-button").ClickAsync();

        // Assert
        cut.Find(".elm-subtitle").TextContent.Trim().ShouldBe("Spring Open");
    }

    [Fact(DisplayName = "Should save a removed logo and reload the tournament when the edit-logo modal is saved")]
    public async Task EditLogo_ShouldSaveAndReload_WhenLogoRemoved()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.EditTournamentLogo.PolicyName);
        _ctx.JSInterop.SetupModule("./Components/FileUpload.razor.js")
            .Setup<string?[]>("getPreviewUrls", _ => true).SetResult([]);

        var withLogo = TournamentDetailResponseFactory.Create(logoUrl: new Uri("https://storage.example.com/logo.png"));
        var withoutLogo = TournamentDetailResponseFactory.Create(logoUrl: null);
        SetupSuccessResponseSequence(withLogo, withoutLogo);

        Neba.Api.Contracts.Tournaments.EditTournamentLogo.EditTournamentLogoRequest? captured = null;
        using var editResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.EditTournamentLogoAsync(
                It.IsAny<string>(),
                It.IsAny<Neba.Api.Contracts.Tournaments.EditTournamentLogo.EditTournamentLogoRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, Neba.Api.Contracts.Tournaments.EditTournamentLogo.EditTournamentLogoRequest, CancellationToken>((_, r, _) => captured = r)
            .ReturnsAsync(editResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        await cut.Find("button.logo-edit-button").ClickAsync();
        await cut.Find(".elm-link-danger").ClickAsync();

        // Act
        await cut.Find("button.neba-btn-primary").ClickAsync();

        // Assert
        captured.ShouldNotBeNull();
        captured.Id.ShouldBe(TournamentDetailResponseFactory.ValidId);
        captured.Input.Logo.ShouldBeNull();
        _mockApi.Verify(
            x => x.GetTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        cut.FindAll(".elm-subtitle").ShouldBeEmpty();
    }

    // ── Footer ───────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should render back link to tournament schedule")]
    public void Render_ShouldRenderBackLink_ToTournamentSchedule()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".tournament-detail__back-link").GetAttribute("href").ShouldBe("/tournaments");
    }

    // ── Manage tournament status ─────────────────────────────────────────────

    [Fact(DisplayName = "Should not show truncate or cancel buttons when user lacks ManageTournamentStatus permission")]
    public void Render_ShouldNotShowStatusActionButtons_WhenUserLacksPermission()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("td-hero__truncate-btn");
        cut.Markup.ShouldNotContain("td-hero__cancel-btn");
    }

    [Fact(DisplayName = "Should show truncate and cancel buttons when user has ManageTournamentStatus permission and tournament is scheduled")]
    public void Render_ShouldShowStatusActionButtons_WhenUserHasPermissionAndTournamentIsScheduled()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find("button.td-hero__truncate-btn").ShouldNotBeNull();
        cut.Find("button.td-hero__cancel-btn").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should not show truncate or cancel buttons when the tournament is already finalized")]
    public void Render_ShouldNotShowStatusActionButtons_WhenTournamentIsAlreadyFinalized()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Completed, titleEligible: true));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("td-hero__truncate-btn");
        cut.Markup.ShouldNotContain("td-hero__cancel-btn");
    }

    [Fact(DisplayName = "Should render the Truncated status badge and eligibility note when the tournament is truncated")]
    public void Render_ShouldShowTruncatedBadgeAndNote_WhenTournamentIsTruncated()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Truncated));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var badge = cut.Find(".td-status-badge");
        badge.ClassList.ShouldContain("td-status-badge--truncated");
        badge.TextContent.ShouldContain("Truncated");
        cut.Markup.ShouldContain("Does not count toward a title");
    }

    [Fact(DisplayName = "Should render the Cancelled status badge and eligibility note when the tournament is cancelled")]
    public void Render_ShouldShowCancelledBadgeAndNote_WhenTournamentIsCancelled()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Cancelled));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var badge = cut.Find(".td-status-badge");
        badge.ClassList.ShouldContain("td-status-badge--cancelled");
        badge.TextContent.ShouldContain("Cancelled");
        cut.Markup.ShouldContain("No official results");
    }

    [Fact(DisplayName = "Should render the not-title-eligible note when the tournament is completed but below the minimum entries")]
    public void Render_ShouldShowNotTitleEligibleNote_WhenTournamentIsCompletedAndNotTitleEligible()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Completed, titleEligible: false));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("td-status-badge");
        cut.Markup.ShouldContain("did not meet the minimum entries for a title");
    }

    [Fact(DisplayName = "Should not render a status badge or eligibility note for a scheduled tournament")]
    public void Render_ShouldNotShowBadgeOrNote_WhenTournamentIsScheduled()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("td-status-badge");
        cut.Markup.ShouldNotContain("td-eligibility-note");
    }

    [Fact(DisplayName = "Should open the truncate confirm dialog when the truncate button is clicked")]
    public void Click_ShouldOpenTruncateConfirmDialog_WhenTruncateButtonIsClicked()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled));
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        cut.Find("button.td-hero__truncate-btn").Click();

        // Assert
        cut.Markup.ShouldContain("Mark tournament truncated?");
    }

    [Fact(DisplayName = "Should close the truncate dialog and make no API call when cancelled")]
    public void CancelTruncate_ShouldCloseDialogAndMakeNoApiCall_WhenCancelled()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled));
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__truncate-btn").Click();

        // Act — a strict mock with no TruncateTournamentAsync setup would throw if called
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Assert
        cut.Markup.ShouldNotContain("Mark tournament truncated?");
    }

    [Fact(DisplayName = "Should show a success toast and reload with the updated status when truncate succeeds")]
    public void ConfirmTruncate_ShouldShowSuccessToastAndReload_WhenTruncateSucceeds()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponseSequence(
            TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, status: TournamentStatus.Scheduled),
            TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, status: TournamentStatus.Truncated));

        using var truncateResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.TruncateTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(truncateResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__truncate-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
        cut.Markup.ShouldContain("td-status-badge--truncated");
        cut.Markup.ShouldNotContain("td-hero__truncate-btn");
    }

    [Fact(DisplayName = "Should show an error toast and stay scheduled when truncate fails")]
    public void ConfirmTruncate_ShouldShowErrorToastAndStayScheduled_WhenTruncateFails()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, status: TournamentStatus.Scheduled));

        using var truncateResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Conflict
        };
        _mockApi
            .Setup(x => x.TruncateTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(truncateResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__truncate-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
        cut.Markup.ShouldNotContain("Mark tournament truncated?");
        cut.Find("button.td-hero__truncate-btn").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should open the cancel confirm dialog when the cancel button is clicked")]
    public void Click_ShouldOpenCancelConfirmDialog_WhenCancelButtonIsClicked()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled));
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        cut.Find("button.td-hero__cancel-btn").Click();

        // Assert
        cut.Markup.ShouldContain("Cancel this tournament?");
    }

    [Fact(DisplayName = "Should show a success toast and reload with the updated status when cancel succeeds")]
    public void ConfirmCancel_ShouldShowSuccessToastAndReload_WhenCancelSucceeds()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponseSequence(
            TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, status: TournamentStatus.Scheduled),
            TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, status: TournamentStatus.Cancelled));

        using var cancelResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.CancelTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cancelResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__cancel-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
        cut.Markup.ShouldContain("td-status-badge--cancelled");
        cut.Markup.ShouldNotContain("td-hero__cancel-btn");
    }

    [Fact(DisplayName = "Should show an error toast and stay scheduled when cancel fails")]
    public void ConfirmCancel_ShouldShowErrorToastAndStayScheduled_WhenCancelFails()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, status: TournamentStatus.Scheduled));

        using var cancelResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Conflict
        };
        _mockApi
            .Setup(x => x.CancelTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cancelResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__cancel-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
        cut.Markup.ShouldNotContain("Cancel this tournament?");
        cut.Find("button.td-hero__cancel-btn").ShouldNotBeNull();
    }

    // ── Delete tournament ────────────────────────────────────────────────────

    [Fact(DisplayName = "Should not show delete button when user lacks DeleteTournament permission")]
    public void Render_ShouldNotShowDeleteButton_WhenUserLacksPermission()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Markup.ShouldNotContain("td-hero__delete-btn");
    }

    [Fact(DisplayName = "Should show delete button when user has DeleteTournament permission")]
    public void Render_ShouldShowDeleteButton_WhenUserHasPermission()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.DeleteTournament.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find("button.td-hero__delete-btn").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should open confirm dialog with tournament name when delete button is clicked")]
    public void Click_ShouldOpenConfirmDialog_WhenDeleteButtonIsClicked()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.DeleteTournament.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(name: "NEBA Winter Championship"));
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        cut.Find("button.td-hero__delete-btn").Click();

        // Assert
        cut.Markup.ShouldContain("Delete tournament?");
        cut.Markup.ShouldContain("NEBA Winter Championship");
    }

    [Fact(DisplayName = "Should close confirm dialog and stay on page when delete is cancelled")]
    public void CancelDelete_ShouldCloseDialogAndStayOnPage_WhenCancelled()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.DeleteTournament.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__delete-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Assert
        cut.Markup.ShouldNotContain("Delete tournament?");
        var navigationManager = _ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.Uri.ShouldNotEndWith("/tournaments");
    }

    [Fact(DisplayName = "Should navigate to /tournaments when delete succeeds")]
    public void ConfirmDelete_ShouldNavigateToTournaments_WhenDeleteSucceeds()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.DeleteTournament.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId));

        using var deleteResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.DeleteTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(deleteResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__delete-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        var navigationManager = _ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.Uri.ShouldEndWith("/tournaments");
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
    }

    [Fact(DisplayName = "Should show error toast and stay on the page when delete is blocked by historical records")]
    public void ConfirmDelete_ShouldShowErrorToastAndStayOnPage_WhenDeleteFails()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.DeleteTournament.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(id: TournamentDetailResponseFactory.ValidId, name: "NEBA Winter Championship"));

        using var deleteResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Conflict
        };
        _mockApi
            .Setup(x => x.DeleteTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(deleteResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__delete-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        cut.Markup.ShouldNotContain("Delete tournament?");
        var navigationManager = _ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.Uri.ShouldNotEndWith("/tournaments");
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should link to the Tournament Portal, with a full page load, for someone who may open it")]
    public void Render_ShouldLinkToPortal_WhenPersonMayOpenIt()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(TournamentPortal.AccessPolicy);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Completed));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var link = cut.Find(".td-hero__portal-btn");
        link.GetAttribute("href").ShouldBe($"/tournaments/{TournamentDetailResponseFactory.ValidId}/portal");
        link.GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Should not link to the Tournament Portal for someone who may not open it")]
    public void Render_ShouldNotLinkToPortal_WhenPersonMayNotOpenIt()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.EditTournament.PolicyName);
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".td-hero__portal-btn").ShouldBeEmpty();
    }

    private void SetupSuccessResponse(TournamentDetailResponse tournament)
    {
        using var response = new StubApiResponse<TournamentDetailResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = tournament
        };

        _mockApi
            .Setup(x => x.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    // First call (initial load) returns `first`; every call after that returns `second` — used to
    // verify a mutation's follow-up ReloadTournamentAsync call picks up the mutation's effect.
    private void SetupSuccessResponseSequence(TournamentDetailResponse first, TournamentDetailResponse second)
    {
        var callCount = 0;

        _mockApi
            .Setup(x => x.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = true,
                StatusCode = System.Net.HttpStatusCode.OK,
                Content = callCount++ == 0 ? first : second
            });
    }

    private void SetupFailureResponse(System.Net.HttpStatusCode statusCode)
    {
        using var response = new StubApiResponse<TournamentDetailResponse>
        {
            IsSuccessStatusCode = false,
            StatusCode = statusCode,
            Content = (TournamentDetailResponse?)null
        };

        _mockApi
            .Setup(x => x.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    [Theory(DisplayName = "Should show the Series callout for a Stage tournament, including a cancelled one")]
    [InlineData("Scheduled", TestDisplayName = "Scheduled")]
    [InlineData("Cancelled", TestDisplayName = "Cancelled")]
    public void Render_ShouldShowSeriesCallout_WhenSeriesStage(string statusName)
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.FromName(statusName),
            series: TournamentSeriesResponseFactory.Create()));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        var callout = cut.Find(".tournament-series-callout");
        callout.TextContent.ShouldContain(TournamentSeriesResponseFactory.ValidName);
        callout.TextContent.ShouldContain("Qualifying Round");
        callout.QuerySelector("a.neba-btn")!.GetAttribute("href")
            .ShouldBe("/series/" + TournamentSeriesResponseFactory.ValidSeriesId);
    }

    [Fact(DisplayName = "Should not show the Series callout when the tournament is not a Stage")]
    public void Render_ShouldNotShowSeriesCallout_WhenNotSeriesStage()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create());

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.FindAll(".tournament-series-callout").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show the eligible bowlers in the main column for a scheduled Invitational")]
    public void Render_ShouldShowEligibleBowlers_WhenScheduledInvitational()
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Scheduled, tournamentType: TournamentType.Invitational));
        SetupEligibleBowlers();

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find(".td-body__main .tournament-detail__section .eligible-bowlers")
            .TextContent.ShouldContain(EligibleBowlerViewModelFactory.ValidName);
        _mockTournamentService.Verify(
            x => x.GetEligibleBowlersAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory(DisplayName = "Should not load or show eligible bowlers unless the tournament is a scheduled Invitational")]
    [InlineData("Invitational", "Completed", TestDisplayName = "Completed Invitational")]
    [InlineData("Invitational", "Truncated", TestDisplayName = "Truncated Invitational")]
    [InlineData("Invitational", "Cancelled", TestDisplayName = "Cancelled Invitational")]
    [InlineData("Singles", "Scheduled", TestDisplayName = "Scheduled Singles")]
    [InlineData("Doubles", "Scheduled", TestDisplayName = "Scheduled Doubles")]
    public void Render_ShouldNotShowEligibleBowlers_WhenNotScheduledInvitational(string typeName, string statusName)
    {
        // Arrange
        SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.FromName(statusName),
            tournamentType: TournamentType.FromName(typeName)));

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        // No setup for the load: the strict mock throws if the page asks for the list.
        cut.FindAll(".eligible-bowlers").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should remove the eligible bowlers once the Invitational is cancelled")]
    public void ConfirmCancel_ShouldRemoveEligibleBowlers_WhenCancelSucceeds()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.ManageTournamentStatus.PolicyName);
        SetupSuccessResponseSequence(
            TournamentDetailResponseFactory.Create(status: TournamentStatus.Scheduled, tournamentType: TournamentType.Invitational),
            TournamentDetailResponseFactory.Create(status: TournamentStatus.Cancelled, tournamentType: TournamentType.Invitational));
        SetupEligibleBowlers();

        using var cancelResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.CancelTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cancelResponse);

        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        cut.Find("button.td-hero__cancel-btn").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        cut.FindAll(".eligible-bowlers").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show the rest of the page while the eligible bowlers are loading")]
    public void Render_ShouldShowPage_WhenEligibleBowlersArePending()
    {
        // Arrange
        SetupScheduledInvitational();
        _mockTournamentService
            .Setup(x => x.GetEligibleBowlersAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<ErrorOr<EligibleBowlersViewModel>>().Task);

        // Act
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Assert
        cut.Find("h1.td-hero__title").ShouldNotBeNull();
        cut.Find(".eligible-bowlers__loading").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should show the list when Try again succeeds after a failed load")]
    public void Retry_ShouldShowEligibleBowlers_WhenSecondLoadSucceeds()
    {
        // Arrange
        SetupScheduledInvitational();
        _mockTournamentService
            .SetupSequence(x => x.GetEligibleBowlersAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<EligibleBowlersViewModel>)Error.Failure())
            .ReturnsAsync((ErrorOr<EligibleBowlersViewModel>)EligibleBowlersViewModelFactory.Create());
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        cut.Find("button.eligible-bowlers__retry").Click();

        // Assert
        cut.Find(".eligible-bowlers").TextContent.ShouldContain(EligibleBowlerViewModelFactory.ValidName);
        cut.FindAll(".eligible-bowlers__error").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show loading and hide the error while a retry is pending")]
    public void Retry_ShouldShowLoading_WhenSecondLoadIsPending()
    {
        // Arrange
        SetupScheduledInvitational();
        _mockTournamentService
            .SetupSequence(x => x.GetEligibleBowlersAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<EligibleBowlersViewModel>)Error.Failure())
            .Returns(new TaskCompletionSource<ErrorOr<EligibleBowlersViewModel>>().Task);
        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        cut.Find("button.eligible-bowlers__retry").Click();

        // Assert
        cut.Find(".eligible-bowlers__loading").ShouldNotBeNull();
        cut.FindAll(".eligible-bowlers__error").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should cancel the eligible bowlers load when disposed while it is pending")]
    public async Task Dispose_ShouldCancelEligibleBowlersLoad_WhenPending()
    {
        // Arrange
        SetupScheduledInvitational();
        var pending = new TaskCompletionSource<ErrorOr<EligibleBowlersViewModel>>();
        var token = CancellationToken.None;
        _mockTournamentService
            .Setup(x => x.GetEligibleBowlersAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((_, ct) => token = ct)
            .Returns(pending.Task);
        _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));

        // Act
        await _ctx.DisposeComponentsAsync();
        pending.SetResult(Error.Failure());

        // Assert
        token.IsCancellationRequested.ShouldBeTrue();
        _ctx.Renderer.UnhandledException.IsCompleted.ShouldBeFalse();
    }

    private void SetupScheduledInvitational()
        => SetupSuccessResponse(TournamentDetailResponseFactory.Create(
            status: TournamentStatus.Scheduled, tournamentType: TournamentType.Invitational));

    private void SetupEligibleBowlers()
        => _mockTournamentService
            .Setup(x => x.GetEligibleBowlersAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(EligibleBowlersViewModelFactory.Create());

    [Fact(DisplayName = "Should not load eligible bowlers when the visitor leaves before the tournament loads")]
    public async Task Dispose_ShouldNotThrow_WhenTournamentLoadsAfterLeaving()
    {
        // Arrange
        var tournament = new TaskCompletionSource<IApiResponse<TournamentDetailResponse>>();
        _mockApi
            .Setup(x => x.GetTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .Returns(tournament.Task);
        _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
        await _ctx.DisposeComponentsAsync();
        using var response = new StubApiResponse<TournamentDetailResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = TournamentDetailResponseFactory.Create(
                status: TournamentStatus.Scheduled, tournamentType: TournamentType.Invitational),
        };

        // Act
        await _ctx.Renderer.Dispatcher.InvokeAsync(() => tournament.SetResult(response));

        // Assert
        _ctx.Renderer.UnhandledException.IsCompleted.ShouldBeFalse();
        _mockTournamentService.Verify(
            x => x.GetEligibleBowlersAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}