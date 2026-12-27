using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Tournaments.Detail.Lanes;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Tournaments.Detail.Lanes;

[UnitTest]
[Component("Website.Tournaments.Lanes")]
public sealed class LaneAssignmentsTests : IDisposable
{
    private const string TournamentId = "01JX0000000000000000000001";
    private const string FirstSquadId = "01JX0000000000000000000002";
    private const string SecondSquadId = "01JX0000000000000000000003";

    private static readonly DateTimeOffset FirstStart = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    private static readonly LaneRowViewModel Smith = LaneRowViewModelFactory.Create(pairStart: 5, spotLetter: "A", bowlerName: "John Smith");
    private static readonly LaneRowViewModel Doe = LaneRowViewModelFactory.Create(pairStart: 5, spotLetter: "C", bowlerName: "Jane Doe");
    private static readonly LaneRowViewModel MovedDoe = LaneRowViewModelFactory.Create(pairStart: 9, spotLetter: "B", bowlerName: "Jane Doe");
    private static readonly LaneRowViewModel Baxter = LaneRowViewModelFactory.Create(pairStart: 7, spotLetter: "A", bowlerName: "Chris Baxter");

    private readonly BunitContext _ctx = new();
    private readonly FakeLaneAssignmentsFeed _feed = new();
    private readonly FakeTimeProvider _time = new(FirstStart.AddHours(-2));

    public LaneAssignmentsTests()
    {
        _ctx.Services.AddSingleton<ILaneAssignmentsFeed>(_feed);
        _ctx.Services.AddSingleton<TimeProvider>(_time);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public void Dispose() => _ctx.Dispose();

    private static LaneAssignmentsViewModel Lanes(LaneRowViewModel[]? first = null, LaneRowViewModel[]? second = null)
        => LaneAssignmentsViewModelFactory.Create(squads:
        [
            LaneSquadViewModelFactory.Create(id: FirstSquadId, startsAt: FirstStart, rows: first ?? [Smith, Doe]),
            LaneSquadViewModelFactory.Create(id: SecondSquadId, startsAt: FirstStart.AddHours(4), rows: second ?? [Baxter])
        ]);

    private IRenderedComponent<LaneAssignments> Render(LaneAssignmentsViewModel? lanes = null, LiveState state = LiveState.Live)
    {
        _feed.Current = LaneAssignmentsSnapshotFactory.Create(state, lanes);

        return _ctx.Render<LaneAssignments>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.DebounceMilliseconds, 0));
    }

    private static Task SearchAsync(IRenderedComponent<LaneAssignments> cut, string term)
        => cut.Find("input").InputAsync(new() { Value = term });

    private static IEnumerable<string> Names(IRenderedComponent<LaneAssignments> cut)
        => cut.FindAll(".lane-squad__name").Select(n => n.TextContent);

    private static IEnumerable<string?> OpenStates(IRenderedComponent<LaneAssignments> cut)
        => cut.FindAll(".lane-squad__toggle").Select(b => b.GetAttribute("aria-expanded"));

    [Fact(DisplayName = "Before the first read finishes the section should say it is loading")]
    public void Render_ShouldShowLoading_BeforeFirstRead()
    {
        // Arrange

        // Act
        var cut = Render(state: LiveState.Connecting);

        // Assert
        _feed.LastTournamentId.ShouldBe(TournamentId);
        cut.Find("h2").TextContent.ShouldBe("Lane assignments");
        cut.Find(".lanes__note").TextContent.Trim().ShouldBe("Loading lane assignments…");
        cut.FindAll("input").ShouldBeEmpty();
    }

    [Theory(DisplayName = "The heading should be hidden from sight only when asked")]
    [InlineData(true, "sr-only", TestDisplayName = "hidden")]
    [InlineData(false, null, TestDisplayName = "shown")]
    public void Render_ShouldHideHeading_WhenAsked(bool hideHeading, string? expectedClass)
    {
        // Arrange
        _feed.Current = LaneAssignmentsSnapshotFactory.Create(LiveState.Live, Lanes());

        // Act
        var cut = _ctx.Render<LaneAssignments>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.HideHeading, hideHeading));

        // Assert
        cut.Find("h2").GetAttribute("class").ShouldBe(expectedClass);
        cut.Find("h2").TextContent.ShouldBe("Lane assignments");
    }

    [Fact(DisplayName = "A failed first read should be said, with the indicator")]
    public void Render_ShouldShowLoadFailure_WhenFirstReadFailed()
    {
        // Arrange

        // Act
        var cut = Render(state: LiveState.Reconnecting);

        // Assert
        cut.Find(".lanes__note").TextContent.Trim().ShouldBe("The lane assignments could not be loaded.");
        cut.Find("[role=status]").TextContent.ShouldBe("Reconnecting…");
    }

    [Fact(DisplayName = "With no lanes yet there should be no search and no indicator")]
    public void Render_ShouldSayNoLanesYet_WhenNobodyHasOne()
    {
        // Arrange

        // Act
        var cut = Render(Lanes(first: [], second: []));

        // Assert
        cut.Find(".lanes__note").TextContent.ShouldBe("No lanes are assigned yet. This list fills in by itself as they are.");
        cut.FindAll("input").ShouldBeEmpty();
        cut.FindComponents<LiveStatus>().ShouldBeEmpty();
    }

    [Theory(DisplayName = "With no lanes yet the indicator should show only when the page cannot tell")]
    [InlineData(LiveState.Reconnecting, TestDisplayName = "Reconnecting")]
    [InlineData(LiveState.Off, TestDisplayName = "Off")]
    public void Render_ShouldShowIndicator_WhenNoLanesAndNotLive(LiveState state)
    {
        // Arrange

        // Act
        var cut = Render(Lanes(first: [], second: []), state);

        // Assert
        cut.FindComponent<LiveStatus>().Instance.State.ShouldBe(state);
    }

    [Fact(DisplayName = "With lanes the section should show search, help, the indicator and the first squad open")]
    public void Render_ShouldShowSquads_WhenThereAreLanes()
    {
        // Arrange

        // Act
        var cut = Render(Lanes());

        // Assert
        cut.FindComponent<HelpButton>().Instance.DocName.ShouldBe("find-your-lane");
        cut.Find("label[for=lane-assignments-search]").TextContent.ShouldBe("Find a bowler");
        cut.FindComponent<LiveStatus>().Instance.State.ShouldBe(LiveState.Live);
        OpenStates(cut).ShouldBe(["true", "false"]);
        cut.FindAll(".lane-squad__label").Select(l => l.TextContent).ShouldBe(["Up next", "Later"]);
        Names(cut).ShouldBe(["John Smith", "Jane Doe"]);
    }

    [Theory(DisplayName = "A finished tournament should have no section")]
    [InlineData(true, TestDisplayName = "When the page opens")]
    [InlineData(false, TestDisplayName = "While the page is open")]
    public void Render_ShouldShowNothing_WhenTheTournamentHasEnded(bool endedAtOpen)
    {
        // Arrange
        var ended = LaneAssignmentsViewModelFactory.Create(hasEnded: true, squads: []);

        // Act
        var cut = Render(endedAtOpen ? ended : Lanes());
        if (!endedAtOpen)
        {
            _feed.Show(ended);
        }

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Trim().ShouldBeEmpty());
    }

    [Theory(DisplayName = "A search should open every squad with a match and count the matches")]
    [InlineData("jane", "1 bowler matches", 1, TestDisplayName = "One")]
    [InlineData("j", "2 bowlers match", 1, TestDisplayName = "Two in one squad")]
    [InlineData("a", "2 bowlers match", 2, TestDisplayName = "Two squads")]
    [InlineData("smth", "No bowlers match “smth”.", 0, TestDisplayName = "None")]
    public async Task Search_ShouldSayHowManyMatch(string term, string expected, int openSquads)
    {
        // Arrange
        var cut = Render(Lanes());

        // Act
        await SearchAsync(cut, term);

        // Assert
        cut.Find(".lanes__found").TextContent.ShouldBe(expected);
        OpenStates(cut).Count(state => state == "true").ShouldBe(openSquads);
    }

    [Fact(DisplayName = "Closing a squad during a search should not change what was open before it")]
    public async Task Search_ShouldKeepTheVisitorsOpenSquads()
    {
        // Arrange
        var cut = Render(Lanes());
        await cut.FindAll(".lane-squad__toggle")[1].ClickAsync(new());

        // Act
        await SearchAsync(cut, "j");
        await cut.Find(".lane-squad__toggle").ClickAsync(new());
        var duringSearch = OpenStates(cut).ToList();
        await SearchAsync(cut, string.Empty);

        // Assert
        duringSearch.ShouldBe(["false"]);
        OpenStates(cut).ShouldBe(["true", "true"]);
    }

    [Fact(DisplayName = "An update should keep the search, the open squads and the order")]
    public async Task Update_ShouldKeepWhatTheVisitorIsDoing()
    {
        // Arrange
        var cut = Render(Lanes());
        await cut.FindAll(".lane-squad__toggle")[1].ClickAsync(new());
        await SearchAsync(cut, "doe");

        // Act
        _time.Advance(TimeSpan.FromHours(6));
        _feed.Show(Lanes(first: [Smith, MovedDoe]));
        await cut.WaitForAssertionAsync(() => cut.Find("h4").TextContent.ShouldBe("Lanes 9-10"));
        await SearchAsync(cut, string.Empty);

        // Assert
        OpenStates(cut).ShouldBe(["true", "true"]);
        cut.FindAll(".lane-squad__time").Select(t => t.TextContent)
            .ShouldBe(["Saturday, January 9, 9:00 AM", "Saturday, January 9, 1:00 PM"]);
    }

    [Fact(DisplayName = "A visible change should be named and highlighted, then both should end")]
    public void Update_ShouldSayWhatChanged_ThenStop()
    {
        // Arrange
        var cut = Render(Lanes());

        // Act
        _feed.Show(Lanes(first: [Smith, MovedDoe]));

        // Assert
        cut.WaitForAssertion(() => cut.Find("[role=status]").TextContent.ShouldBe("Updated: lanes 5-6 and 9-10"));
        cut.FindAll(".lane-squad__row--new .lane-squad__name").ShouldHaveSingleItem().TextContent.ShouldBe("Jane Doe");

        _time.Advance(LaneAssignments.HighlightFor);

        cut.WaitForAssertion(() => cut.FindAll(".lane-squad__row--new").ShouldBeEmpty());
        cut.Find("[role=status]").TextContent.ShouldBe("Live: lane changes show here as they happen.");
    }

    [Fact(DisplayName = "A change the visitor cannot see should not be announced")]
    public async Task Update_ShouldSayNothing_WhenTheChangeIsHidden()
    {
        // Arrange
        var cut = Render(Lanes());
        await SearchAsync(cut, "smith");

        // Act
        _feed.Show(Lanes(first: [Smith, MovedDoe]), LiveState.Reconnecting);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindComponent<LiveStatus>().Instance.State.ShouldBe(LiveState.Reconnecting));
        cut.FindComponent<LiveStatus>().Instance.UpdatedText.ShouldBeNull();
        Names(cut).ShouldBe(["John Smith"]);
    }

    [Fact(DisplayName = "A change in a closed squad should not be announced")]
    public void Update_ShouldSayNothing_WhenTheSquadIsClosed()
    {
        // Arrange
        var cut = Render(Lanes());

        // Act
        _feed.Show(Lanes(second: [MovedDoe]), LiveState.Reconnecting);

        // Assert
        cut.WaitForAssertion(() => cut.FindComponent<LiveStatus>().Instance.State.ShouldBe(LiveState.Reconnecting));
        cut.FindComponent<LiveStatus>().Instance.UpdatedText.ShouldBeNull();
        OpenStates(cut).ShouldBe(["true", "false"]);
    }

#nullable disable
    [Fact(DisplayName = "An update that fails should be handed to Blazor")]
    public async Task Update_ShouldDispatchTheError_WhenItFails()
    {
        // Arrange
        Render(Lanes());

        // Act
        _feed.Show(LaneAssignmentsViewModelFactory.Create() with { Squads = null });
        var error = await _ctx.Renderer.UnhandledException.WaitAsync(TimeSpan.FromSeconds(30), Xunit.TestContext.Current.CancellationToken);

        // Assert
        error.ShouldBeOfType<ArgumentNullException>();
    }
#nullable enable

    [Fact(DisplayName = "While someone types, the count should keep the term it was made with")]
    public async Task Search_ShouldKeepTheLastTermsText_WhileTyping()
    {
        // Arrange
        _feed.Current = LaneAssignmentsSnapshotFactory.Create(lanes: Lanes());
        var cut = _ctx.Render<LaneAssignments>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.DebounceMilliseconds, 200));
        _ = SearchAsync(cut, "smth");
        await cut.WaitForAssertionAsync(() => cut.Find(".lanes__found").TextContent.ShouldBe("No bowlers match “smth”."));

        // Act
        _ = SearchAsync(cut, "smthx");

        // Assert
        cut.Find(".lanes__found").TextContent.ShouldBe("No bowlers match “smth”.");
        await cut.WaitForAssertionAsync(() => cut.Find(".lanes__found").TextContent.ShouldBe("No bowlers match “smthx”."));
    }

    [Fact(DisplayName = "Leaving the page should end the subscription, and a late update should do nothing")]
    public async Task Dispose_ShouldUnsubscribe()
    {
        // Arrange
        var cut = Render(Lanes());
        var renders = cut.RenderCount;

        // Act
        cut.Instance.Dispose();
        var subscribers = _feed.SubscriberCount;
        _feed.LastCallback!(LaneAssignmentsSnapshotFactory.Create(lanes: Lanes(first: [Smith, MovedDoe])));
        await cut.InvokeAsync(() => { });

        // Assert
        subscribers.ShouldBe(0);
        cut.RenderCount.ShouldBe(renders);
    }
}