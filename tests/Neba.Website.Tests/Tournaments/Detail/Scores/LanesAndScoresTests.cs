using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.FeatureManagement;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.ListSquadScores;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail.Lanes;
using Neba.Website.Server.Tournaments.Detail.Scores;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Detail.Scores;

[UnitTest]
[Component("Website.Tournaments.Scores")]
public sealed class LanesAndScoresTests : IDisposable
{
    private StubApiResponse<SquadScoresResponse>? _response;
    private const string TournamentId = "01JX0000000000000000000001";

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly Mock<IFeatureManager> _features = new(MockBehavior.Strict);

    public LanesAndScoresTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_features.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton<ILaneAssignmentsFeed>(new FakeLaneAssignmentsFeed());
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(TimeProvider.System);
    }

    public void Dispose()
    {
        _response?.Dispose();
        _ctx.Dispose();
    }

    private void Flag(bool isOn)
        => _features.Setup(x => x.IsEnabledAsync("SquadScores_Singles")).ReturnsAsync(isOn);

    private void Returns(SquadScoresResponse scores)
    {
        _response = new StubApiResponse<SquadScoresResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = scores
        };
        _api.Setup(x => x.ListSquadScoresAsync(TournamentId, It.IsAny<CancellationToken>())).ReturnsAsync(_response);
    }

    private IRenderedComponent<LanesAndScores> Render(bool isScheduled = true, string? squadId = null)
        => _ctx.Render<LanesAndScores>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.TournamentType, "Singles")
            .Add(c => c.IsScheduled, isScheduled)
            .Add(c => c.SquadId, squadId));

    private static bool IsHidden(IRenderedComponent<LanesAndScores> cut, string section)
        => cut.Find(section).ParentElement!.HasAttribute("hidden");

    [Fact(DisplayName = "With the flag off no scores are asked for")]
    public void Render_ShouldNotCallTheApi_WhenFlagIsOff()
    {
        // Arrange
        Flag(false);

        // Act
        var cut = Render();

        // Assert - the strict API mock would throw on a call.
        cut.FindAll(".scores").ShouldBeEmpty();
        cut.FindAll(".scores-switch").ShouldBeEmpty();
        cut.Find("h2").ClassList.ShouldNotContain("sr-only");
    }

    [Theory(DisplayName = "Each tournament type should read its own flag")]
    [InlineData("Non-Champions", "SquadScores_NonChampions", TestDisplayName = "Non-Champions")]
    [InlineData("Senior / Women", "SquadScores_SeniorWomen", TestDisplayName = "Senior / Women")]
    [InlineData("Doubles", "SquadScores_Doubles", TestDisplayName = "Doubles")]
    public void Render_ShouldReadTheTypesFlag(string tournamentType, string flag)
    {
        // Arrange - the strict mock would throw on any other flag.
        _features.Setup(x => x.IsEnabledAsync(flag)).ReturnsAsync(false);

        // Act
        var cut = _ctx.Render<LanesAndScores>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.TournamentType, tournamentType)
            .Add(c => c.IsScheduled, true));

        // Assert
        cut.FindAll(".scores").ShouldBeEmpty();
        _features.Verify(x => x.IsEnabledAsync(flag), Times.Once);
    }

    [Theory(DisplayName = "Scores should not show until a squad has some")]
    [InlineData(false, TestDisplayName = "no squads")]
    [InlineData(true, TestDisplayName = "squads with no scores")]
    public void Render_ShouldShowNoScores_WhenNobodyHasAny(bool hasSquad)
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create(
            hasSquad ? [SquadStandingsResponseFactory.Create(finished: [])] : []));

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".scores").ShouldBeEmpty();
        cut.FindAll(".scores-switch").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed load should be said and leave the lanes")]
    public void Render_ShouldKeepLanes_WhenLoadFails()
    {
        // Arrange
        Flag(true);
        _api.Setup(x => x.ListSquadScoresAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("down"));

        // Act
        var cut = Render();

        // Assert
        cut.WaitForAssertion(
            () => cut.Find(".scores-switch__error").TextContent.ShouldBe("Squad scores could not be loaded."),
            TimeSpan.FromSeconds(30));
        cut.FindAll("#lane-assignments").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A loading line should show while the call runs")]
    public void Render_ShouldShowLoading_WhileTheCallRuns()
    {
        // Arrange
        Flag(true);
        var pending = new TaskCompletionSource<IApiResponse<SquadScoresResponse>>();
        _api.Setup(x => x.ListSquadScoresAsync(TournamentId, It.IsAny<CancellationToken>())).Returns(pending.Task);

        // Act
        var cut = Render();

        // Assert
        cut.Find(".scores-switch__loading").TextContent.ShouldBe("Loading squad scores…");
    }

    [Theory(DisplayName = "While scheduled the switch should show, on scores only when the address names a squad")]
    [InlineData(null, false, TestDisplayName = "no squad named")]
    [InlineData(SquadStandingsResponseFactory.ValidSquadId, true, TestDisplayName = "squad named")]
    public void Render_ShouldShowSwitch_WhenScheduled(string? squadId, bool showsScores)
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());

        // Act
        var cut = Render(squadId: squadId);

        // Assert
        cut.FindAll(".scores-switch button").Count.ShouldBe(2);
        IsHidden(cut, "#lane-assignments").ShouldBe(showsScores);
        cut.FindAll(".scores").Count.ShouldBe(showsScores ? 1 : 0);
        cut.FindAll("h2").ShouldAllBe(heading => heading.ClassList.Contains("sr-only"));
    }

    [Fact(DisplayName = "A finished tournament should show scores only")]
    public void Render_ShouldShowScoresOnly_WhenFinished()
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());

        // Act
        var cut = Render(isScheduled: false);

        // Assert
        cut.FindAll(".scores-switch").ShouldBeEmpty();
        cut.FindAll("#lane-assignments").ShouldBeEmpty();
        IsHidden(cut, ".scores").ShouldBeFalse();
        cut.Find("h2").ClassList.ShouldNotContain("sr-only");
    }

    [Fact(DisplayName = "A finished tournament with results should switch between them and the scores")]
    public async Task Switch_ShouldShowResultsFirst_WhenFinished()
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());
        var cut = _ctx.Render<LanesAndScores>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.TournamentType, "Singles")
            .Add(c => c.IsScheduled, false)
            .Add(c => c.HasResults, true)
            .Add(c => c.Results, "<p id=\"results\">Standings</p>"));
        var buttons = cut.FindAll(".scores-switch button");
        buttons[0].TextContent.ShouldBe("Results");
        IsHidden(cut, "#results").ShouldBeFalse();
        cut.FindAll(".scores").ShouldBeEmpty();

        // Act
        await buttons[1].ClickAsync(new());

        // Assert
        IsHidden(cut, "#results").ShouldBeTrue();
        IsHidden(cut, ".scores").ShouldBeFalse();
    }

    [Fact(DisplayName = "The switch should move between the two and keep the lanes rendered")]
    public async Task Switch_ShouldKeepLanesRendered()
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());
        var cut = Render();
        var lanes = cut.FindComponent<LaneAssignments>().Instance;

        // Act
        await cut.FindAll(".scores-switch button")[1].ClickAsync(new());

        // Assert
        IsHidden(cut, "#lane-assignments").ShouldBeTrue();
        cut.FindComponent<LaneAssignments>().Instance.ShouldBeSameAs(lanes);
    }

    [Fact(DisplayName = "Scores should stay built after switching away from them")]
    public async Task Switch_ShouldKeepScoresRendered_OnceShown()
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());
        var cut = Render();
        var buttons = cut.FindAll(".scores-switch button");
        await buttons[1].ClickAsync(new());
        var scores = cut.FindComponent<SquadScoresSection>().Instance;

        // Act
        await buttons[0].ClickAsync(new());

        // Assert
        IsHidden(cut, ".scores").ShouldBeTrue();
        cut.FindComponent<SquadScoresSection>().Instance.ShouldBeSameAs(scores);
    }

    [Fact(DisplayName = "Picking a squad should put it in the address")]
    public async Task PickSquad_ShouldPutItInTheAddress()
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());
        var cut = Render(isScheduled: false);

        // Act
        await cut.Find(".scores__picker button").ClickAsync(new());

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri
            .ShouldEndWith("squad=" + SquadStandingsResponseFactory.ValidSquadId);
    }

    private IRenderedComponent<LanesAndScores> RenderWithFunds(string? squadId = null, bool isScheduled = false)
        => _ctx.Render<LanesAndScores>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.TournamentType, "Singles")
            .Add(c => c.IsScheduled, isScheduled)
            .Add(c => c.HasResults, !isScheduled)
            .Add(c => c.SquadId, squadId)
            .Add(c => c.Results, "<p id=\"results\">Standings</p>")
            .Add(c => c.Funds, [SidePrizeFundViewModelFactory.Create(
                winners: [TournamentResultViewModelFactory.Create(place: 1, prizeMoney: 550m)])]));

    [Fact(DisplayName = "With fund winners and no scores the switch should move between results and the fund")]
    public async Task Switch_ShouldShowFund_WhenThereAreNoScores()
    {
        // Arrange
        Flag(false);
        var cut = RenderWithFunds();
        var buttons = cut.FindAll(".scores-switch button");
        buttons.Select(b => b.TextContent).ShouldBe(["Results", SidePrizeFundViewModelFactory.ValidName]);
        IsHidden(cut, "#results").ShouldBeFalse();
        IsHidden(cut, ".fund-results").ShouldBeTrue();

        // Act
        await buttons[1].ClickAsync(new());

        // Assert
        IsHidden(cut, "#results").ShouldBeTrue();
        IsHidden(cut, ".fund-results").ShouldBeFalse();
    }

    [Fact(DisplayName = "With fund winners and scores the switch should offer all three")]
    public async Task Switch_ShouldOfferResultsFundAndScores()
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create());
        var cut = RenderWithFunds();
        var buttons = cut.FindAll(".scores-switch button");
        buttons.Select(b => b.TextContent).ShouldBe(["Results", SidePrizeFundViewModelFactory.ValidName, "Squad scores"]);

        // Act
        await buttons[2].ClickAsync(new());

        // Assert
        IsHidden(cut, "#results").ShouldBeTrue();
        IsHidden(cut, ".fund-results").ShouldBeTrue();
        IsHidden(cut, ".scores").ShouldBeFalse();
    }

    [Theory(DisplayName = "An address naming a squad should still show the first view when there are no scores")]
    [InlineData(true, TestDisplayName = "with fund winners")]
    [InlineData(false, TestDisplayName = "without")]
    public void Render_ShouldShowFirstView_WhenSquadNamedButNoScores(bool hasFunds)
    {
        // Arrange
        Flag(true);
        Returns(SquadScoresResponseFactory.Create([]));

        // Act
        var cut = hasFunds
            ? RenderWithFunds(squadId: SquadStandingsResponseFactory.ValidSquadId)
            : Render(squadId: SquadStandingsResponseFactory.ValidSquadId);

        // Assert
        IsHidden(cut, hasFunds ? "#results" : "#lane-assignments").ShouldBeFalse();
    }
}
