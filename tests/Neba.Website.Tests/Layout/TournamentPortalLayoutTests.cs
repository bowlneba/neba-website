using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit.Testing;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.TournamentPortalLayout")]
public sealed class TournamentPortalLayoutTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ToastService _toastService = new();
    private readonly DefaultHttpContext _http = new();

    public TournamentPortalLayoutTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        SignIn(Permissions.ManageTournamentStatus);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);

        _ctx.Services.AddSingleton(httpContextAccessor.Object);
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(TournamentAreaCatalog.Create());
        _ctx.Services.AddScoped<PortalTournamentLoader>();
        _ctx.Services.AddSingleton(sp =>
            new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private void SignIn(Permissions permission)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims(new Claim(Permissions.ClaimType, permission.Value));
    }

    private void Answer(HttpStatusCode status, TournamentDetailResponse? tournament = null)
        => _api
            .Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = status == HttpStatusCode.OK,
                StatusCode = status,
                Content = tournament,
            });

    private IRenderedComponent<TournamentPortalLayout> Render(string path = $"/tournaments/{Id}/portal")
    {
        _http.Request.Path = path;

        // ToastHost reads it.
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<TournamentPortalLayout>(parameters => parameters
            .AddCascadingValue<HttpContext>(_http)
            .Add(layout => layout.Body, "<h1>The page</h1>"));
    }

    [Fact(DisplayName = "Should name the tournament, show its logo and hold the page")]
    public void Render_ShouldShowTournament_WhenFound()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(
            name: "Winter Singles",
            startDate: new DateOnly(2027, 1, 16),
            endDate: new DateOnly(2027, 1, 17),
            logoUrl: new Uri("https://example.com/logo.png"),
            bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create(name: "Riverside Lanes")));

        // Act
        var cut = Render();

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Winter Singles");
        cut.Find(".tournament-text span").TextContent.ShouldBe("January 16 to 17, 2027, at Riverside Lanes");
        cut.Find("header img").GetAttribute("src").ShouldBe("https://example.com/logo.png");
        cut.Find("main h1").TextContent.ShouldBe("The page");
        cut.Find(".portal-back").GetAttribute("href").ShouldBe($"/tournaments/{Id}");
        cut.Find(".portal-back-text").TextContent.ShouldBe("Back to tournament");
        cut.FindAll(".portal--band").Count.ShouldBe(1);
        cut.Find("nav[aria-label='Tournament Portal'] a[aria-current]").GetAttribute("href").ShouldBe($"/tournaments/{Id}/portal");
        _http.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Theory(DisplayName = "Side Cuts should be in the sidebar for a singles tournament only")]
    [InlineData(1, 1, TestDisplayName = "Singles")]
    [InlineData(2, 0, TestDisplayName = "Team")]
    public void Render_ShouldOfferSideCuts_OnlyWhenNotATeamEvent(int teamSize, int links)
    {
        // Arrange
        SignIn(Permissions.SetSideCuts);
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(teamSize: teamSize));

        // Act
        var cut = Render();

        // Assert
        cut.FindAll($"nav[aria-label='Tournament Portal'] a[href='/tournaments/{Id}/portal/side-cuts']").Count.ShouldBe(links);
    }

    [Fact(DisplayName = "A tournament that does not exist should be refused, with no areas to open")]
    public void Render_ShouldRefuse_WhenTournamentDoesNotExist()
    {
        // Arrange
        Answer(HttpStatusCode.NotFound);

        // Act
        var cut = Render();

        // Assert
        _http.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        cut.FindAll(".no-access").Count.ShouldBe(1);
        cut.Markup.ShouldNotContain("The page");
        cut.FindAll("nav[aria-label='Tournament Portal'] a").ShouldBeEmpty();
        cut.Find(".portal-back").GetAttribute("href").ShouldBe("/tournaments");
        cut.Find(".portal-back-text").TextContent.ShouldBe("Back to tournaments");
    }

    [Fact(DisplayName = "When the tournament cannot be loaded, the frame should stay and offer another try")]
    public void Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        Answer(HttpStatusCode.InternalServerError);

        // Act
        var cut = Render();

        // Assert
        _http.Response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        cut.Find("header strong").TextContent.ShouldBe("Tournament Portal");
        cut.Find("main h1").TextContent.ShouldBe("We could not load this tournament");
        cut.Find("main a").TextContent.ShouldBe("Try again");
        cut.FindAll("nav[aria-label='Tournament Portal'] a").ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "A refused page should keep the tournament of the address that was asked for")]
    public void Render_ShouldShowTournament_WhenPageStandsInForRefusedOne()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(name: "Winter Singles"));
        _http.Features.Set<IStatusCodeReExecuteFeature>(new StatusCodeReExecuteFeature
        {
            OriginalPath = $"/tournaments/{Id}/portal/nothing",
            OriginalPathBase = string.Empty,
        });

        // Act
        var cut = Render(TournamentPortal.NoAccessRoute);

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Winter Singles");
        cut.Find("main h1").TextContent.ShouldBe("The page");
        cut.FindAll("nav a[aria-current]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "An address outside the portal should get the page without a call for a tournament")]
    public void Render_ShouldNotLoadTournament_WhenAddressIsOutsidePortal()
    {
        // Arrange
        // Act
        var cut = Render($"/tournaments/{Id}");

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Tournament Portal");
        cut.Find("main h1").TextContent.ShouldBe("The page");
        cut.Find(".portal-back").GetAttribute("href").ShouldBe("/tournaments");
        _api.Verify(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A person with no area should get the frame without a call for the tournament")]
    public void Render_ShouldNotLoadTournament_WhenPersonHasNoArea()
    {
        // Arrange
        SignIn(Permissions.CreateArticle);

        // Act
        var cut = Render();

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Tournament Portal");
        _api.Verify(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}