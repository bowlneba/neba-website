using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.SidePrizeFunds;

[UnitTest]
[Component("Website.Tournaments.Portal.SidePrizeFundsPage")]
public sealed class SidePrizeFundsPageTests : IDisposable
{
    private const string Id = SidePrizeFundIds.ValidTournamentId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ISidePrizeFundsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();

    private Func<IApiResponse<SidePrizeFundsResponse>> _answer;

    public SidePrizeFundsPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create());
        _api.Setup(api => api.ListAsync(Id, It.IsAny<CancellationToken>())).Returns(() => Task.FromResult(_answer()));

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(_toasts);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
        _toasts.Dispose();
    }

    private IRenderedComponent<SidePrizeFundsPage> Render()
        => _ctx.Render<SidePrizeFundsPage>(parameters => parameters.Add(page => page.Id, Id));

    [Fact(DisplayName = "Each fund should show who can win, its total and a link to its winners")]
    public void Render_ShouldListFunds()
    {
        // Arrange
        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create(funds:
        [
            SidePrizeFundResponseFactory.Create(),
            SidePrizeFundResponseFactory.Create(id: "2", name: "Senior Fund", winners: [SidePrizeFundWinnerResponseFactory.Create()])
        ]));

        // Act
        var cut = Render();

        // Assert
        var rows = cut.FindAll("tbody tr");
        rows[0].TextContent.ShouldContain("Under 18");
        rows[0].TextContent.ShouldContain("$600");
        rows[0].TextContent.ShouldContain("Choose winners");
        rows[1].TextContent.ShouldContain("1 saved");
        cut.Find("a.neba-btn-primary").GetAttribute("href").ShouldBe($"/tournaments/{Id}/portal/side-prize-funds/new");
    }

    [Fact(DisplayName = "No funds should say what a fund is for")]
    public void Render_ShouldShowEmpty()
    {
        // Arrange
        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create(funds: []));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("No side prize funds yet.");
    }

    [Fact(DisplayName = "A team tournament should offer no funds")]
    public void Render_ShouldRefuseTeams()
    {
        // Arrange
        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create(teamSize: 2, funds: []));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Team tournaments have no side prize funds.");
        cut.FindAll("a.neba-btn-primary").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A load that fails should say so and offer to try again")]
    public void Render_ShouldOfferRetry()
    {
        // Arrange
        var failing = true;
        _answer = () => failing
            ? _responses.Failed<SidePrizeFundsResponse>(HttpStatusCode.BadRequest)
            : _responses.Ok(SidePrizeFundsResponseFactory.Create());
        var cut = Render();
        cut.Markup.ShouldContain("Unable to Load");

        // Act
        failing = false;
        cut.Find("button.neba-btn-secondary").Click();

        // Assert
        cut.FindAll("tbody tr").ShouldHaveSingleItem();
    }
}
