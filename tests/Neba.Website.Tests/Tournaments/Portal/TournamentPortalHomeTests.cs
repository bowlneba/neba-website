using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalHome")]
public sealed class TournamentPortalHomeTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);

    public TournamentPortalHomeTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddScoped<PortalTournamentLoader>();
        _ctx.Services.AddSingleton(sp =>
            new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TournamentPortalHome> Render(TournamentDetailResponse tournament)
    {
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = true,
                StatusCode = HttpStatusCode.OK,
                Content = tournament,
            });
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<TournamentPortalHome>(parameters => parameters.Add(page => page.Id, Id));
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
}