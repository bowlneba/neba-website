using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Samples;

using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalHome")]
public sealed class TournamentPortalHomeTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ToastService _toastService = new();
    private readonly Mock<IClientTimeZoneService> _timeZone = new(MockBehavior.Strict);
    private readonly BunitAuthorizationContext _auth;

    public TournamentPortalHomeTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(_timeZone.Object);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddScoped<PortalTournamentLoader>();
        _ctx.Services.AddSingleton(sp =>
            new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        AnswerSquads();
    }

    private void AnswerSquads(params DateTimeOffset[] startTimes)
        => _api.Setup(api => api.ListSquadsAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<CollectionResponse<SquadResponse>>
            {
                IsSuccessStatusCode = true,
                StatusCode = HttpStatusCode.OK,
                Content = new CollectionResponse<SquadResponse>
                {
                    Items = [.. startTimes.Select((startsAt, index) => new SquadResponse { SquadId = $"squad-{index}", StartsAt = startsAt })],
                },
            });

    private static DateTimeOffset Eastern(int day, int hour)
        => new(2027, 1, day, hour, 0, 0, TimeSpan.FromHours(-5));

    private static string[] RowsIn(IRenderedComponent<TournamentPortalHome> cut, string section)
        => [.. cut.FindAll($"{section} li div").Select(row => string.Join(": ", row.Children.Select(child => child.TextContent)))];

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private void Answer(TournamentDetailResponse tournament)
        => _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = true,
                StatusCode = HttpStatusCode.OK,
                Content = tournament,
            });

    private IRenderedComponent<TournamentPortalHome> Render(TournamentDetailResponse tournament)
    {
        Answer(tournament);
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<TournamentPortalHome>(parameters => parameters.Add(page => page.Id, Id));
    }

    [Fact(DisplayName = "Should show the sample to a person who may open the sample areas")]
    public void Render_ShouldShowSample_WhenPersonMayOpenSampleAreas()
    {
        // Arrange
        _auth.SetPolicies(SampleAreas.Policy);

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        cut.Markup.ShouldContain("Running order");
        var links = cut.FindAll("a").Select(link => link.GetAttribute("href")).ToArray();
        links.ShouldNotContain(href => href!.Contains("/squads/", StringComparison.Ordinal));
        cut.FindAll("strong").Select(item => item.TextContent).ShouldNotContain("Lane pattern");
    }

    [Theory(DisplayName = "Should call the lane pattern real only to a person who gets its row")]
    [InlineData(true, TestDisplayName = "May set")]
    [InlineData(false, TestDisplayName = "May not set")]
    public void Render_ShouldMentionPatternInNotice_OnlyWhenPersonMaySetIt(bool maySet)
    {
        // Arrange
        _auth.SetPolicies(maySet ? [SampleAreas.Policy, TournamentAreas.LanePatternPolicy] : [SampleAreas.Policy]);

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        cut.Markup.Contains("status, squads, entry fee, lane pattern and danger zone", StringComparison.Ordinal).ShouldBe(maySet);
    }

    [Fact(DisplayName = "Should list the lane pattern as missing, with a way to choose one, while there is none")]
    public void Render_ShouldListPatternAsMissing_WhenNoneIsSet()
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.SetLanePattern.Value));

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        RowsIn(cut, ".overview-missing").ShouldContain("Lane pattern: None chosen yet");
        cut.Find(".overview-missing a").GetAttribute("href").ShouldBe($"/tournaments/{Id}/portal/lane-pattern");
        RowsIn(cut, ".overview-done").ShouldNotContain(row => row.StartsWith("Lane pattern", StringComparison.Ordinal));
    }

    [Theory(DisplayName = "Should list a set lane pattern with its name and whether bowlers can see it")]
    [InlineData(true, "Kegel Broadway", "Hidden from bowlers until January 15, 2099, 6:00 PM.", TestDisplayName = "Hidden")]
    [InlineData(false, "Kegel Broadway. Bowlers can see it.", TestDisplayName = "Visible")]
    public void Render_ShouldListPatternAsSetUp_WhenOneIsSet(bool hidden, params string[] expectedLines)
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.SetLanePattern.Value));
        var reveal = new DateTimeOffset(hidden ? 2099 : 2020, 1, 15, 23, 0, 0, TimeSpan.Zero);
        _timeZone.Setup(service => service.ToLocalAsync(reveal))
            .ReturnsAsync(new DateTimeOffset(hidden ? 2099 : 2020, 1, 15, 18, 0, 0, TimeSpan.FromHours(-5)));

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create(
            oilPatternRevealDateTime: reveal, oilPatterns: [TournamentDetailOilPatternResponseFactory.Create()]));

        // Assert
        cut.FindAll(".overview-done li")[0].QuerySelectorAll("small").Select(line => line.TextContent).ShouldBe(expectedLines);
        RowsIn(cut, ".overview-missing").ShouldNotContain(row => row.StartsWith("Lane pattern", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Should not name the lane pattern to a person who may not set it")]
    public void Render_ShouldLeaveOutPatternRow_WhenPersonMayNotSetIt()
    {
        // Arrange
        _auth.SetPolicies(SampleAreas.Policy);

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create(oilPatterns: [TournamentDetailOilPatternResponseFactory.Create()]));

        // Assert
        cut.Markup.ShouldNotContain("Kegel Broadway");
    }

    [Fact(DisplayName = "Should leave out the sample, whose links would be refused, for a person who may only delete")]
    public void Render_ShouldShowDangerZoneAlone_WhenPersonMayOnlyDelete()
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.DeleteTournament.Value));

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        cut.Markup.ShouldNotContain("Running order");
        cut.FindAll(".danger-zone-delete").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should load the tournament again after it is cancelled")]
    public void Cancel_ShouldReloadTournament_WhenItSucceeds()
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.ManageTournamentStatus.Value));
        var cut = Render(TournamentDetailResponseFactory.Create());
        cut.Find(".danger-zone-cancel").Click();

        using var cancelled = new StubApiResponse<object> { IsSuccessStatusCode = true, StatusCode = HttpStatusCode.NoContent };
        _api.Setup(api => api.CancelTournamentAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(cancelled);
        Answer(TournamentDetailResponseFactory.Create(status: TournamentStatus.Cancelled));

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        cut.Find(".page-head p").TextContent.ShouldBe("Singles. Cancelled.");
        cut.FindAll(".danger-zone").ShouldBeEmpty();
    }

    private void AnswerFailure()
        => _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = false,
                StatusCode = HttpStatusCode.InternalServerError,
            });

    [Fact(DisplayName = "Should leave out the description and the danger zone when the tournament cannot be loaded")]
    public void Render_ShouldLeaveOutFacts_WhenLoadFails()
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.ManageTournamentStatus.Value));
        AnswerFailure();
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        // Act
        var cut = _ctx.Render<TournamentPortalHome>(parameters => parameters.Add(page => page.Id, Id));

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Overview");
        cut.FindAll(".page-head p").ShouldBeEmpty();
        cut.FindAll(".danger-zone").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should leave the lane pattern row out when the tournament cannot be read")]
    public void Render_ShouldLeaveOutPatternRow_WhenLoadFails()
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.SetLanePattern.Value));
        AnswerFailure();
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        // Act
        var cut = _ctx.Render<TournamentPortalHome>(parameters => parameters.Add(page => page.Id, Id));

        // Assert
        cut.Markup.ShouldNotContain("None chosen yet");
        cut.Markup.ShouldNotContain("Entry fee</strong>");
    }

    [Fact(DisplayName = "Should leave the squads row out when the squads cannot be read")]
    public void Render_ShouldLeaveOutSquadsRow_WhenSquadsFail()
    {
        // Arrange
        _api.Setup(api => api.ListSquadsAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<CollectionResponse<SquadResponse>>
            {
                IsSuccessStatusCode = false,
                StatusCode = HttpStatusCode.InternalServerError,
            });

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        cut.FindAll(".halves strong").Select(item => item.TextContent).ShouldBe(["Entry fee"]);
    }

    [Fact(DisplayName = "Should keep what is on the page when the load after an action fails")]
    public void Cancel_ShouldKeepPage_WhenReloadFails()
    {
        // Arrange
        _auth.SetClaims(new Claim(Permissions.ClaimType, Permissions.ManageTournamentStatus.Value));
        var cut = Render(TournamentDetailResponseFactory.Create());
        cut.Find(".danger-zone-cancel").Click();

        using var cancelled = new StubApiResponse<object> { IsSuccessStatusCode = true, StatusCode = HttpStatusCode.NoContent };
        _api.Setup(api => api.CancelTournamentAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(cancelled);
        AnswerFailure();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        cut.Find(".page-head p").TextContent.ShouldBe("Singles. Scheduled.");
        cut.FindAll(".danger-zone").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should reuse the layout's copy of the tournament while drawn on the server")]
    public async Task Render_ShouldReuseLoadedTournament_WhenStatic()
    {
        // Arrange
        Answer(TournamentDetailResponseFactory.Create());
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        await _ctx.Services.GetRequiredService<PortalTournamentLoader>().GetAsync(Id, Xunit.TestContext.Current.CancellationToken);

        // Act
        var cut = _ctx.Render<TournamentPortalHome>(parameters => parameters.Add(page => page.Id, Id));

        // Assert
        cut.Find(".page-head p").TextContent.ShouldBe("Singles. Scheduled.");
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Should show the tournament's real type, center and status")]
    public void Render_ShouldShowFacts_WhenTournamentHasCenter()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create(bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create()));

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Overview");
        cut.Find(".page-head p").TextContent.ShouldBe("Singles at Acme Lanes, Springfield, MA. Scheduled.");
    }

    [Fact(DisplayName = "Should leave the center out while the tournament has none")]
    public void Render_ShouldLeaveOutCenter_WhenThereIsNone()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        cut.Find(".page-head p").TextContent.ShouldBe("Singles. Scheduled.");
    }

    [Fact(DisplayName = "Should never show the lane pattern, which bowlers may not see yet, or the placeholder reservations")]
    public void Render_ShouldHidePatternAndReservations_WhenApiReturnsThem()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create(
            reservations: 999, patternLengthCategory: "SecretLength", patternRatioCategory: "SecretRatio"));

        // Assert
        cut.Markup.ShouldNotContain("999");
        cut.Markup.ShouldNotContain("Secret");
    }

    [Theory(DisplayName = "Should count the real squads by the day they bowl")]
    [InlineData(new[] { 9 }, "One squad scheduled: One on Saturday", TestDisplayName = "One")]
    [InlineData(new[] { 9, 9, 10 }, "Three squads scheduled: Two on Saturday, one on Sunday", TestDisplayName = "Two days")]
    [InlineData(new[] { 9, 16 }, "Two squads scheduled: One on January 9, one on January 16", TestDisplayName = "Same weekday")]
    public void Render_ShouldCountSquads_WhenTheyAreScheduled(int[] days, string expected)
    {
        // Arrange
        AnswerSquads([.. days.Select((day, index) => Eastern(day, 9 + index))]);

        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        RowsIn(cut, ".overview-done").ShouldContain(expected);
    }

    [Fact(DisplayName = "Should list squads and the entry fee as missing while the tournament has neither")]
    public void Render_ShouldListSquadsAndFeeAsMissing_WhenThereAreNone()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create() with { EntryFee = null });

        // Assert
        RowsIn(cut, ".overview-missing").ShouldBe(["Squads: None scheduled yet", "Entry fee: Not set"]);
        cut.FindAll(".overview-done").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should show the real entry fee, with cents only when it has them")]
    [InlineData(90, "Entry fee: $90", TestDisplayName = "Whole")]
    [InlineData(87.5, "Entry fee: $87.50", TestDisplayName = "Cents")]
    public void Render_ShouldShowEntryFee_WhenOneIsSet(double fee, string expected)
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create() with { EntryFee = (decimal)fee });

        // Assert
        RowsIn(cut, ".overview-done").ShouldContain(expected);
    }
}
