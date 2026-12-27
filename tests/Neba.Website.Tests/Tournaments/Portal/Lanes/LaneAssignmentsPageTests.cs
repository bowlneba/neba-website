using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.ListRegistrations;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Lanes;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class LaneAssignmentsPageTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;
    private const string First = "01JX0000000000000000000811";
    private const string Second = "01JX0000000000000000000812";
    private static readonly DateTimeOffset Nine = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly FakeTimeProvider _timeProvider = new(Nine);
    private readonly FakeStreams _streams = new();
    private readonly FakeLogger<LaneAssignmentsPage> _logger = new();

    private Func<IApiResponse<SquadRegistrationsResponse>> _answer;
    private Func<IApiResponse<CollectionResponse<SquadResponse>>> _squads;
    private string _status = "Scheduled";
    private int _reads;

    public LaneAssignmentsPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => _responses.Ok(OnLane(5, "A"));
        _squads = () => _responses.Ok(Squads(First, Second));

        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Ok(TournamentDetailResponseFactory.Create(status: TournamentStatus.FromName(_status)))));
        _api.Setup(api => api.ListSquadsAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_squads()));
        _api.Setup(api => api.ListRegistrationsAsync(Id, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                Interlocked.Increment(ref _reads);
                return Task.FromResult(_answer());
            });

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton<TimeProvider>(_timeProvider);
        _ctx.Services.AddSingleton<ITournamentChangeStreams>(_streams);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton<ILogger<LaneAssignmentsPage>>(_logger);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddScoped<PortalTournamentLoader>();
    }

    private int Reads => Volatile.Read(ref _reads);

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
    }

    [Fact(DisplayName = "The page should show the squad's pairs, counts and title")]
    public void Render_ShouldShowTheSquad()
    {
        // Arrange

        // Act
        var cut = Render(First);

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Lane Assignments");
        cut.FindAll(".pair h2").Select(heading => heading.TextContent).ShouldBe(["Lanes 5-6", "Lanes 9-10"]);
        cut.Find(".counts").TextContent.ShouldContain("Paid");
        cut.Markup.ShouldContain("Lanes are assigned in the management software and show here.");
    }

    [Fact(DisplayName = "Each bowler's side cut should color their row and count at the top")]
    public void Render_ShouldShowSideCuts()
    {
        // Arrange
        var women = SquadSideCutResponseFactory.Create(name: "Women", color: "#F9A6D8", displayOrder: 1);
        _answer = () => _responses.Ok(SquadRegistrationsResponseFactory.Create(
            registrations:
            [
                RegistrationResponseFactory.Create(status: "Paid", sideCutId: women.SideCutId)
            ],
            sideCuts: [women]));

        // Act
        var cut = Render(First);

        // Assert
        cut.Find("li.row").GetAttribute("style").ShouldBe("--cut:#F9A6D8");
        cut.Find("li.row .tag").TextContent.ShouldBe("Women");
        cut.FindAll("dl > div").Select(item => item.TextContent.Trim()).ShouldContain(text => text.StartsWith("Women", StringComparison.Ordinal) && text.EndsWith('1'));
    }

    [Fact(DisplayName = "A tournament with no side cuts should show no side cut counts or colors")]
    public void Render_ShouldShowNoSideCuts_WhenThereAreNone()
    {
        // Arrange

        // Act
        var cut = Render(First);

        // Assert
        cut.FindAll(".swatch").ShouldBeEmpty();
        cut.FindAll("li.row.in-cut").ShouldBeEmpty();
        cut.Find(".counts").TextContent.ShouldNotContain("Side cut");
    }

    [Fact(DisplayName = "With no squads the page should say so")]
    public void Render_ShouldSayThereAreNoSquads()
    {
        // Arrange
        _squads = () => _responses.Ok(Squads());

        // Act
        var cut = Render(null);

        // Assert
        cut.Markup.ShouldContain("This tournament has no squads yet.");
    }

    [Fact(DisplayName = "A load that ends after the person has left should not pull them back")]
    public async Task Render_ShouldStayAway_WhenThePersonLeftWhileLoading()
    {
        // Arrange
        var squads = new TaskCompletionSource<IApiResponse<CollectionResponse<SquadResponse>>>();
        _api.Setup(api => api.ListSquadsAsync(Id, It.IsAny<CancellationToken>())).Returns(squads.Task);
        var navigation = _ctx.Services.GetRequiredService<BunitNavigationManager>();
        var cut = Render(null);
        navigation.NavigateTo($"/tournaments/{Id}/portal");

        // Act
        await cut.InvokeAsync(() => squads.SetResult(_responses.Ok(Squads(First))));

        // Assert
        navigation.Uri.ShouldEndWith($"/tournaments/{Id}/portal");
    }

    [Fact(DisplayName = "The first squad entered while the page is open should be opened")]
    public async Task Update_ShouldOpenTheSquad_WhenTheFirstOneIsAdded()
    {
        // Arrange
        _squads = () => _responses.Ok(Squads());
        var navigation = _ctx.Services.GetRequiredService<BunitNavigationManager>();
        Render(null);
        _squads = () => _responses.Ok(Squads(First));

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await _ctx.Renderer.Dispatcher.InvokeAsync(() => { });
        SpinWait.SpinUntil(() => navigation.Uri.EndsWith(First + "/lanes", StringComparison.Ordinal), TimeSpan.FromSeconds(5))
            .ShouldBeTrue();
    }

    [Theory(DisplayName = "An address with no squad should go on to the current one, replacing the address")]
    [InlineData(0, First, TestDisplayName = "As the first squad starts")]
    [InlineData(3, Second, TestDisplayName = "An hour before the second")]
    public void Render_ShouldGoToTheCurrentSquad_WhenTheAddressNamesNone(int hoursLater, string current)
    {
        // Arrange
        _timeProvider.Advance(TimeSpan.FromHours(hoursLater));
        var navigation = _ctx.Services.GetRequiredService<BunitNavigationManager>();

        // Act
        Render(null);

        // Assert
        navigation.Uri.ShouldEndWith($"/tournaments/{Id}/portal/squads/{current}/lanes");
        navigation.History.First().Options.ReplaceHistoryEntry.ShouldBeTrue();
    }

    [Fact(DisplayName = "A squad ID in another letter case should still be found")]
    public void Render_ShouldFindTheSquad_WhenTheIdIsInLowerCase()
    {
        // Arrange

        // Act
        var cut = Render("01jx0000000000000000000811");

        // Assert
        cut.FindAll(".pair").Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A squad of another tournament should say so, with a link to the current one")]
    public void Render_ShouldSayUnknownSquad()
    {
        // Arrange

        // Act
        var cut = Render("01JX0000000000000000000999");

        // Assert
        cut.Markup.ShouldContain("That squad is not in this tournament.");
        cut.FindAll("a").ShouldContain(link => link.GetAttribute("href") == $"/tournaments/{Id}/portal/lanes");
        cut.FindAll("option").ShouldContain(option => option.TextContent == "Choose a squad");
    }

    [Fact(DisplayName = "A squad with nobody in it should say so below the empty pairs")]
    public void Render_ShouldSayNobodyIsRegistered()
    {
        // Arrange
        _answer = () => _responses.Ok(SquadRegistrationsResponseFactory.Create(registrations: []));

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("Nobody is registered for this squad yet.");
        cut.FindAll(".pair p").ShouldHaveSingleItem().TextContent.ShouldBe("Empty");
        cut.FindAll("input[type=search]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed first read should offer to try again")]
    public async Task TryAgain_ShouldReadAgain_WhenTheFirstReadFailed()
    {
        // Arrange
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(HttpStatusCode.InternalServerError);
        var cut = Render(First);
        cut.Markup.ShouldContain("Unable to Load");
        _answer = () => _responses.Ok(OnLane(5, "A"));

        // Act
        await cut.FindAll("button").Single(button => button.TextContent == "Try again").ClickAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".pair").Count.ShouldBe(2));
    }

    [Fact(DisplayName = "A squad list that cannot be loaded should offer to try again")]
    public async Task TryAgain_ShouldLoadAgain_WhenTheSquadListFailed()
    {
        // Arrange
        _squads = () => _responses.Failed<CollectionResponse<SquadResponse>>(HttpStatusCode.InternalServerError);
        var cut = Render(First);
        cut.Markup.ShouldContain("Unable to Load");
        _squads = () => _responses.Ok(Squads(First, Second));

        // Act
        await cut.FindAll("button").Single(button => button.TextContent == "Try again").ClickAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".pair").Count.ShouldBe(2));
    }

    [Fact(DisplayName = "A tournament that cannot be loaded should offer to try again")]
    public async Task TryAgain_ShouldLoadAgain_WhenTheTournamentFailed()
    {
        // Arrange
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Failed<TournamentDetailResponse>(HttpStatusCode.InternalServerError)));
        var cut = Render(First);
        cut.Markup.ShouldContain("Unable to Load");
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Ok(TournamentDetailResponseFactory.Create())));

        // Act
        await cut.FindAll("button").Single(button => button.TextContent == "Try again").ClickAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".pair").Count.ShouldBe(2));
    }

    [Fact(DisplayName = "A first read that failed should show the squad once the API answers, with no click")]
    public async Task Update_ShouldShowTheSquad_WhenTheFirstReadFailed()
    {
        // Arrange
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(HttpStatusCode.InternalServerError);
        var cut = Render(First);
        _answer = () => _responses.Ok(OnLane(5, "A"));

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".pair").Count.ShouldBe(2));
        cut.Markup.ShouldNotContain("Unable to Load");
    }

    [Fact(DisplayName = "A first load that failed should show the squad once the API answers, with no click")]
    public async Task Update_ShouldShowTheSquad_WhenTheFirstLoadFailed()
    {
        // Arrange
        _squads = () => _responses.Failed<CollectionResponse<SquadResponse>>(HttpStatusCode.InternalServerError);
        var cut = Render(First);
        _squads = () => _responses.Ok(Squads(First, Second));

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".pair").Count.ShouldBe(2));
        cut.Markup.ShouldNotContain("Unable to Load");
    }

    [Fact(DisplayName = "A tournament that is not there should not be asked for again")]
    public void Render_ShouldNotFollow_WhenTheTournamentIsNotFound()
    {
        // Arrange
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Failed<TournamentDetailResponse>(HttpStatusCode.NotFound)));

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        _streams.Watches.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Bowlers with no lane should be listed apart from the pairs")]
    public void Render_ShouldListThem_WhenBowlersHaveNoLane()
    {
        // Arrange
        _answer = () => _responses.Ok(SquadRegistrationsResponseFactory.Create(
            registrations:
            [
                RegistrationResponseFactory.Create(registrationId: "placed", bowlerName: "Pat Jones", laneNumber: 5),
                RegistrationResponseFactory.Create(registrationId: "waiting", bowlerName: "Sam Lee", hasLane: false)
            ],
            lanePairs: [LanePairResponseFactory.Create(firstLane: 5)]));

        // Act
        var cut = Render(First);

        // Assert
        cut.Find(".no-lane h2").TextContent.ShouldBe("No lane yet");
        cut.FindAll(".no-lane li").ShouldHaveSingleItem().TextContent.Trim().ShouldBe("Sam Lee");
    }

    [Fact(DisplayName = "With everyone on a lane there should be no No lane yet list")]
    public void Render_ShouldShowNoList_WhenEveryoneHasALane()
    {
        // Arrange

        // Act
        var cut = Render(First);

        // Assert
        cut.FindAll(".no-lane").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A squad the server no longer has should say so, and show no names")]
    public void Render_ShouldSayUnknownSquad_WhenTheReadFindsNone()
    {
        // Arrange
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(HttpStatusCode.NotFound);

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("That squad is not in this tournament.");
        cut.Markup.ShouldNotContain(RegistrationResponseFactory.ValidBowlerName);
        _streams.Watches.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Going on from a removed squad should not come back to it")]
    public Task GoToCurrent_ShouldReadTheSquadsAgain_WhenTheSquadWasRemoved()
    {
        // Arrange
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(HttpStatusCode.NotFound);
        var cut = Render(First);
        _squads = () => _responses.Ok(Squads(Second));
        var navigation = _ctx.Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo(TournamentAreas.LaneAssignments.Href(Id));

        // Act
        cut.Render(parameters => parameters.Add(page => page.SquadId, (string?)null));

        // Assert
        return cut.WaitForAssertionAsync(() => navigation.Uri.ShouldEndWith(Second + "/lanes"));
    }

    [Fact(DisplayName = "Live updates that break should be logged, and the page should say they are off")]
    public async Task Update_ShouldSayUpdatesAreOff_WhenTheStreamBreaks()
    {
        // Arrange
        var cut = Render(First);

        // Act
        _streams.Watches.Single().Fail();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".live-status [role=status]").TextContent
            .ShouldBe("Live updates are off. Reload the page to see changes."));
        var record = _logger.Collector.GetSnapshot().Single(entry => entry.Level == LogLevel.Error);
        record.Message.ShouldContain(Id);
        record.Exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "A later failed read should keep the list and say Reconnecting")]
    public async Task Update_ShouldKeepTheList_WhenALaterReadFails()
    {
        // Arrange
        var cut = Render(First);
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(HttpStatusCode.InternalServerError);

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".live-status [role=status]").TextContent.ShouldBe("Reconnecting…"));
        cut.Markup.ShouldContain(RegistrationResponseFactory.ValidBowlerName);
    }

    [Theory(DisplayName = "Losing access should take the names off the screen")]
    [InlineData(HttpStatusCode.Forbidden, TestDisplayName = "403")]
    [InlineData(HttpStatusCode.Unauthorized, TestDisplayName = "401")]
    public async Task Update_ShouldClearTheList_WhenAccessIsRefused(HttpStatusCode status)
    {
        // Arrange
        var cut = Render(First);
        cut.Markup.ShouldContain(RegistrationResponseFactory.ValidBowlerName);
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(status);

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("You no longer have access to this list."));
        cut.Markup.ShouldNotContain(RegistrationResponseFactory.ValidBowlerName);
        // The page lets go of the stream just after it draws the message, and that draws nothing for bUnit to wait on.
        SpinWait.SpinUntil(() => _streams.Watches.Single().IsDisposed, TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    [Fact(DisplayName = "An ended tournament should say so and open no stream")]
    public void Render_ShouldNotFollow_WhenTheTournamentHasEnded()
    {
        // Arrange
        _status = "Completed";

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("This tournament has ended.");
        cut.FindAll(".live-status").ShouldBeEmpty();
        _streams.Watches.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler who changes lanes should be marked, and the mark should go away")]
    public async Task Update_ShouldMarkTheMove_WhenABowlerChangesLanes()
    {
        // Arrange
        var cut = Render(First);
        _streams.Watches.Single().Listen();
        await cut.WaitForAssertionAsync(() => Reads.ShouldBe(2));
        _answer = () => _responses.Ok(OnLane(9, "B"));

        // Act
        _timeProvider.Advance(LiveReader.BetweenReads);
        _streams.Watches.Single().Change();

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".live-status [role=status]").TextContent.ShouldBe("Updated: lanes 5-6 and 9-10"));
        cut.Find(".tag.moved").TextContent.ShouldBe("Moved");

        _timeProvider.Advance(LaneAssignmentsPage.ShowMovesFor);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".tag.moved").ShouldBeEmpty());
    }

    [Fact(DisplayName = "A second move should be marked for its own full time")]
    public async Task Update_ShouldKeepTheNewMark_WhenASecondMoveComesBeforeTheFirstEnds()
    {
        // Arrange
        var cut = Render(First);
        _streams.Watches.Single().Listen();
        await cut.WaitForAssertionAsync(() => Reads.ShouldBe(2));
        await MoveAsync(cut, 9, "Updated: lanes 5-6 and 9-10");
        var first = LaneAssignmentsPage.ShowMovesFor - TimeSpan.FromSeconds(2);
        _timeProvider.Advance(first);
        await MoveAsync(cut, 5, "Updated: lanes 5-6 and 9-10");

        // Act: past the end of the first mark's time, and short of the second's.
        _timeProvider.Advance(TimeSpan.FromSeconds(3));

        // Assert
        cut.FindAll(".tag.moved").ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A squad added later should show at the next change")]
    public Task Update_ShouldShowTheNewSquad_WhenOneIsAdded()
    {
        // Arrange
        _squads = () => _responses.Ok(Squads(First));
        var cut = Render(First);
        cut.FindAll(".squad-row a").ShouldBeEmpty();
        _squads = () => _responses.Ok(Squads(First, Second));

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        return cut.WaitForAssertionAsync(() => cut.FindAll(".squad-row a").Count.ShouldBe(2));
    }

    [Fact(DisplayName = "A squad removed while the page is open should take its names off the screen")]
    public async Task Update_ShouldSayUnknownSquad_WhenTheSquadIsRemoved()
    {
        // Arrange
        var cut = Render(First);
        _squads = () => _responses.Ok(Squads(Second));

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("That squad is not in this tournament."));
        cut.Markup.ShouldNotContain(RegistrationResponseFactory.ValidBowlerName);
    }

    [Fact(DisplayName = "After the shown squad is removed, later squads should still show")]
    public async Task Update_ShouldKeepFollowing_WhenTheSquadIsRemoved()
    {
        // Arrange
        var cut = Render(First);
        _squads = () => _responses.Ok(Squads(Second));
        _streams.Watches.Single().Listen();
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("That squad is not in this tournament."));
        _squads = () => _responses.Ok(Squads(Second, "01JX0000000000000000000813"));

        // Act
        _timeProvider.Advance(LiveReader.BetweenReads);
        _streams.Watches.Single().Change();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".squad-row a").Count.ShouldBe(2));
    }

    [Fact(DisplayName = "A tournament that ends while the page is open should say so and stop following")]
    public async Task Update_ShouldStopFollowing_WhenTheTournamentEnds()
    {
        // Arrange
        var cut = Render(First);
        _status = "Completed";

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("This tournament has ended."));
        cut.Markup.ShouldContain(RegistrationResponseFactory.ValidBowlerName);
        SpinWait.SpinUntil(() => _streams.Watches.Single().IsDisposed, TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    [Fact(DisplayName = "A later failed tournament read should keep the list and say Reconnecting")]
    public async Task Update_ShouldSayReconnecting_WhenALaterTournamentReadFails()
    {
        // Arrange
        var cut = Render(First);
        _squads = () => _responses.Failed<CollectionResponse<SquadResponse>>(HttpStatusCode.InternalServerError);

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".live-status [role=status]").TextContent.ShouldBe("Reconnecting…"));
        cut.Markup.ShouldContain(RegistrationResponseFactory.ValidBowlerName);
    }

    [Fact(DisplayName = "Another squad should clear the search and stop the first squad's updates")]
    public async Task ChangeSquad_ShouldStartAfresh_WhenTheAddressChanges()
    {
        // Arrange
        var cut = Render(First);
        await cut.Find("input[type=search]").InputAsync("smith");

        // Act
        cut.Render(parameters => parameters.Add(page => page.SquadId, Second));

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find("a[aria-current=page]").GetAttribute("href")!.ShouldEndWith(Second + "/lanes"));
        cut.Find("input[type=search]").GetAttribute("value").ShouldBeNullOrEmpty();
        SpinWait.SpinUntil(() => _streams.Watches.Count == 2 && _streams.Watches[0].IsDisposed, TimeSpan.FromSeconds(5))
            .ShouldBeTrue();
        _streams.Watches[1].IsDisposed.ShouldBeFalse();
    }

    [Fact(DisplayName = "An answer that comes back after the squad changed should not show")]
    public async Task ChangeSquad_ShouldIgnoreALateAnswer()
    {
        // Arrange
        var late = new TaskCompletionSource<IApiResponse<SquadRegistrationsResponse>>();
        _api.Setup(api => api.ListRegistrationsAsync(Id, First, It.IsAny<CancellationToken>())).Returns(late.Task);
        var cut = Render(First);
        cut.Render(parameters => parameters.Add(page => page.SquadId, Second));

        // Act
        late.SetResult(_responses.Ok(SquadRegistrationsResponseFactory.Create(
            registrations: [RegistrationResponseFactory.Create(bowlerName: "Late Larry")],
            lanePairs: [LanePairResponseFactory.Create(firstLane: 11)])));
        await cut.WaitForAssertionAsync(() => cut.FindAll(".pair").Count.ShouldBe(2));

        // Assert
        cut.Markup.ShouldNotContain("Late Larry");
    }

    [Theory(DisplayName = "A search should say how many bowlers match, and offer the first eight")]
    [InlineData(1, "1 bowler matches.", 1, TestDisplayName = "One")]
    [InlineData(3, "3 bowlers match.", 3, TestDisplayName = "Several")]
    [InlineData(9, "9 bowlers match. The first 8 are here, and all are marked below.", 8, TestDisplayName = "More than eight")]
    [InlineData(0, "No bowlers match “smith”.", 0, TestDisplayName = "None")]
    public async Task Search_ShouldAnswer(int matching, string expected, int buttons)
    {
        // Arrange
        _answer = () => _responses.Ok(SquadRegistrationsResponseFactory.Create(
            registrations:
            [
                RegistrationResponseFactory.Create(registrationId: "other", bowlerName: "Pat Jones", laneNumber: 5),
                .. Enumerable.Range(0, matching).Select(i => RegistrationResponseFactory.Create(
                    registrationId: $"r{i}", bowlerName: $"Smith {i}", laneNumber: 9))
            ],
            lanePairs: [LanePairResponseFactory.Create(firstLane: 5), LanePairResponseFactory.Create(firstLane: 9)]));
        var cut = Render(First);

        // Act
        await cut.Find("input[type=search]").InputAsync("smith");

        // Assert
        cut.Find(".found [role=status]").TextContent.ShouldBe(expected);
        cut.FindAll(".found button").Count.ShouldBe(buttons);
        cut.FindAll(".pair mark").Count.ShouldBe(matching);
    }

    [Theory(DisplayName = "An answer should move focus to the bowler's pair, or to the No lane yet list")]
    [InlineData(true, TestDisplayName = "On a pair")]
    [InlineData(false, TestDisplayName = "No lane yet")]
    public async Task Answer_ShouldMoveFocus(bool hasLane)
    {
        // Arrange
        _answer = () => _responses.Ok(SquadRegistrationsResponseFactory.Create(
            registrations: [RegistrationResponseFactory.Create(laneNumber: 5, hasLane: hasLane)],
            lanePairs: [LanePairResponseFactory.Create(firstLane: 5)]));
        var cut = Render(First);
        await cut.Find("input[type=search]").InputAsync("dave");

        // Act
        await cut.Find(".found button").ClickAsync();

        // Assert
        // Only one thing here can take focus: a bowler with no lane has no pair, and with a lane there is no list.
        _ctx.JSInterop.VerifyFocusAsyncInvoke(calledTimes: 1);
    }

    [Fact(DisplayName = "The search should stay when the list updates")]
    public async Task Update_ShouldKeepTheSearch()
    {
        // Arrange
        var cut = Render(First);
        await cut.Find("input[type=search]").InputAsync("dave");
        _answer = () => _responses.Ok(OnLane(9, "B"));

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".found button").TextContent.ShouldContain("9-10 B"));
        cut.Find("input[type=search]").GetAttribute("value").ShouldBe("dave");
    }

    [Fact(DisplayName = "The policy on the page should be the one for View Registrations")]
    public void Policy_ShouldMatchThePermission()
    {
        // Arrange

        // Act
        const string policy = TournamentAreas.LaneAssignmentsPolicy;

        // Assert
        policy.ShouldBe(Neba.Api.Contracts.Security.Permissions.ViewRegistrations.PolicyName);
    }

    private async Task MoveAsync(IRenderedComponent<LaneAssignmentsPage> cut, int lane, string updated)
    {
        var reads = Reads;
        _answer = () => _responses.Ok(OnLane(lane, "B"));
        _timeProvider.Advance(LiveReader.BetweenReads);
        _streams.Watches.Single().Change();
        await cut.WaitForAssertionAsync(() => Reads.ShouldBeGreaterThan(reads));
        await cut.WaitForAssertionAsync(() => cut.Find(".live-status [role=status]").TextContent.ShouldBe(updated));
    }

    private IRenderedComponent<LaneAssignmentsPage> Render(string? squadId)
    {
        if (squadId is null)
        {
            // The page goes on to a squad only from its own address.
            _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(TournamentAreas.LaneAssignments.Href(Id));
        }

        return _ctx.Render<LaneAssignmentsPage>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.SquadId, squadId));
    }

    private static CollectionResponse<SquadResponse> Squads(params string[] ids)
        => new()
        {
            Items = [.. ids.Select((id, index) => SquadResponseFactory.Create(squadId: id, startsAt: Nine.AddHours(index * 4)))]
        };

    private static SquadRegistrationsResponse OnLane(int lane, string spot) => SquadRegistrationsResponseFactory.Create(
        registrations: [RegistrationResponseFactory.Create(laneNumber: lane, spotLetter: spot)],
        lanePairs: [LanePairResponseFactory.Create(firstLane: 5), LanePairResponseFactory.Create(firstLane: 9)]);
}