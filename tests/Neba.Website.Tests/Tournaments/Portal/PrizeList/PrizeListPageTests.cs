using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.PrizeList;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.PrizeList;

[UnitTest]
[Component("Website.Tournaments.Portal.PrizeListPage")]
public sealed class PrizeListPageTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _tournaments = new(MockBehavior.Strict);
    private readonly Mock<IPrizeListApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();
    private readonly BunitAuthorizationContext _auth;

    private Func<IApiResponse<PrizeListResponse>> _answer;
    private TournamentStatus _status = TournamentStatus.Completed;

    public PrizeListPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => _responses.Ok(PrizeListResponseFactory.Create());

        _tournaments.Setup(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string id, CancellationToken _) => Task.FromResult(_responses.Ok(
                TournamentDetailResponseFactory.Create(id: id, status: _status))));
        _api.Setup(api => api.GetPrizeListAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_answer()));

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(_tournaments.Object);
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddScoped<PortalTournamentLoader>();
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(_toasts);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
        _toasts.Dispose();
    }

    private IRenderedComponent<PrizeListPage> Render()
        => _ctx.Render<PrizeListPage>(parameters => parameters.Add(page => page.Id, Id));

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<PrizeListPage> cut, string text)
        => cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    private static IEnumerable<string> Legends(IRenderedComponent<PrizeListPage> cut)
        => cut.FindAll("legend").Select(legend => legend.TextContent);

    private void Answer(PrizeListResponse response) => _answer = () => _responses.Ok(response);

    [Fact(DisplayName = "A list never saved should say so, offer to save and hold back the make")]
    public void Render_ShouldShowSuggestions_WhenNeverSaved()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.Find(".pl-saved").TextContent.ShouldStartWith("Not saved yet.");
        Button(cut, "Save").HasAttribute("disabled").ShouldBeFalse();
        Button(cut, "Make prize list").HasAttribute("disabled").ShouldBeTrue();
        cut.Find("#pl-make-why").TextContent.ShouldBe("Save before making the list.");
        Legends(cut).ShouldBe(["High qualifier", "High side cut", "Bowling balls", "Place prizes"]);
        cut.Markup.ShouldContain("Not made yet");
    }

    [Fact(DisplayName = "A saved list should hold back the save and allow the make")]
    public void Render_ShouldAllowMake_WhenSaved()
    {
        // Arrange
        Answer(PrizeListResponseFactory.Create(savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc));

        // Act
        var cut = Render();

        // Assert
        cut.Find(".pl-saved").TextContent.ShouldBe("Saved July 11 at 6:00 PM.");
        Button(cut, "Save").HasAttribute("disabled").ShouldBeTrue();
        Button(cut, "Make prize list").HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "Doubles with a title should drop the side cut and show the title entry")]
    public void Render_ShouldFollowTheType()
    {
        // Arrange
        Answer(PrizeListResponseFactory.Create(
            teamSize: 2, titleEligible: true, titleWinners: [TitleWinnerResponseFactory.Create()]));

        // Act
        var cut = Render();

        // Assert
        Legends(cut).ShouldBe(["High qualifier", "Bowling balls", "Tournament of Champions entry", "Place prizes"]);
    }

    [Fact(DisplayName = "An unused entry paid as cash should start at the entry fee and be saved with its SMART mark")]
    public async Task Save_ShouldSendUnusedEntryCash_WhenTicked()
    {
        // Arrange
        var holder = PrizeBowlerResponseFactory.Create(
            bowlerId: "01JSTX1234567890ABCDEFGH2K", name: "Jo Bennett", mayTakeScholarship: true);
        Answer(PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc, unusedEntryHolders: [holder]));
        SavePrizeListRequest? sent = null;
        _api.Setup(api => api.SavePrizeListAsync(Id, It.IsAny<SavePrizeListRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, SavePrizeListRequest request, CancellationToken _) => sent = request)
            .Returns(() => Task.FromResult<IApiResponse>(_responses.Accepted()));
        var cut = Render();
        var id = "#pl-unused-" + holder.BowlerId;
        cut.FindAll(id).ShouldBeEmpty();

        // Act
        await cut.FindAll("label.pl-tick")
            .Single(label => label.TextContent.Contains("Paid as cash", StringComparison.Ordinal))
            .QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = true });
        var amount = cut.Find(id).GetAttribute("value");
        await Button(cut, "Save").ClickAsync();

        // Assert
        amount.ShouldBe("150");
        var prize = sent.ShouldNotBeNull().PrizeList.SidePrizes
            .Single(p => p.Kind == SidePrizeKind.UnusedEntry.Value);
        prize.BowlerId.ShouldBe(holder.BowlerId);
        prize.Amount.ShouldBe(150m);
        prize.IsScholarship.ShouldBeTrue();
    }

    [Fact(DisplayName = "A load that fails should say so and offer to try again")]
    public void Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        var failing = true;
        _answer = () => failing
            ? _responses.Failed<PrizeListResponse>(HttpStatusCode.BadRequest)
            : _responses.Ok(PrizeListResponseFactory.Create());
        var cut = Render();
        cut.Markup.ShouldContain("Unable to Load");

        // Act
        failing = false;
        cut.Find("button.neba-btn-secondary").Click();

        // Assert
        cut.FindAll(".pl-saved").ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A permission removed since sign-in should show No Access")]
    public void Render_ShouldShowNoAccess_WhenTheApiRefuses()
    {
        // Arrange
        _answer = () => _responses.Failed<PrizeListResponse>(HttpStatusCode.Forbidden);

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("No Access");
        cut.FindAll("fieldset").ShouldBeEmpty();
    }

    [Theory(DisplayName = "A list that is not open should say why, and keep any copy's link")]
    [InlineData("Cancelled", "This tournament was cancelled", TestDisplayName = "Cancelled")]
    [InlineData("Completed", "Prizes can be entered once this tournament's results arrive", TestDisplayName = "No results")]
    [InlineData("Scheduled", "Prizes can be entered once the tournament is completed", TestDisplayName = "Not completed")]
    public void Render_ShouldSayWhyClosed(string status, string expected)
    {
        // Arrange
        _status = TournamentStatus.FromName(status);
        _auth.SetPolicies(TournamentAreas.ArtifactsPolicy);
        Answer(PrizeListResponseFactory.Create(isOpen: false, publicCopy: SavedPrizeListCopyResponseFactory.Create()));

        // Act
        var cut = Render();

        // Assert
        cut.Find(".pl > p").TextContent.ShouldStartWith(expected);
        cut.FindAll("fieldset").ShouldBeEmpty();
        cut.FindAll(".pl-copies a").ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Without the files permission a copy should show with no link")]
    public void Render_ShouldHideTheLink_WithoutViewArtifacts()
    {
        // Arrange
        Answer(PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            publicCopy: SavedPrizeListCopyResponseFactory.Create(isOutOfDate: true)));

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".pl-copies a").ShouldBeEmpty();
        cut.Find(".pl-copies .pl-warn").TextContent.ShouldBe("Out of date: make the list again.");
    }

    [Fact(DisplayName = "A save should send the form, show a toast and read the list again")]
    public async Task Save_ShouldReload_WhenSaved()
    {
        // Arrange
        var isSaved = false;
        _answer = () => _responses.Ok(PrizeListResponseFactory.Create(
            savedAtUtc: isSaved ? PrizeListResponseFactory.ValidSavedAtUtc : null));
        SavePrizeListRequest? sent = null;
        _api.Setup(api => api.SavePrizeListAsync(Id, It.IsAny<SavePrizeListRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, SavePrizeListRequest request, CancellationToken _) =>
            {
                (sent, isSaved) = (request, true);
                return Task.FromResult(_responses.Accepted());
            });
        var cut = Render();
        for (var i = 0; i < 2; i++)
        {
            await cut.Find("button[aria-label='Remove ball 1']").ClickAsync();
        }

        // Act
        await Button(cut, "Save").ClickAsync();

        // Assert
        sent.ShouldNotBeNull().TournamentId.ShouldBe(Id);
        sent.PrizeList.SidePrizes.ShouldBeEmpty();
        cut.Find(".pl-saved").TextContent.ShouldStartWith("Saved ");
        _toasts.Current.ShouldNotBeNull().Message.ShouldBe("The prize list was saved.");
    }

    [Fact(DisplayName = "A save with a missing bowler should stop at the page")]
    public async Task Save_ShouldShowProblems()
    {
        // Arrange
        var cut = Render();

        // Act
        await Button(cut, "Save").ClickAsync();

        // Assert
        cut.FindAll(".pl-problem").Select(p => p.TextContent)
            .ShouldAllBe(text => text == "Choose the bowler for this ball, or remove it.");
        cut.FindAll(".pl-problem").Count.ShouldBe(2);
    }

    [Theory(DisplayName = "A save or make that fails should say why and keep the page")]
    [InlineData(HttpStatusCode.Conflict, "Another save is running.", TestDisplayName = "Refused")]
    [InlineData(HttpStatusCode.BadRequest, "Not saved. Try again.", TestDisplayName = "Failed")]
    public async Task Save_ShouldShowTheReason_WhenItFails(HttpStatusCode status, string expected)
    {
        // Arrange
        Answer(PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            sidePrizes: [SidePrizeResponseFactory.Create()]));
        var refusal = status == HttpStatusCode.Conflict
            ? await _responses.ProblemWriteAsync(status, "Another save is running.")
            : _responses.FailedWrite(status);
        _api.Setup(api => api.SavePrizeListAsync(Id, It.IsAny<SavePrizeListRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(refusal);
        var cut = Render();
        await cut.Find("#pl-hq-amount").InputAsync(new ChangeEventArgs { Value = "80" });

        // Act
        await Button(cut, "Save").ClickAsync();

        // Assert
        cut.Find("[role='alert']").TextContent.ShouldContain(expected);
        cut.Find("#pl-hq-amount").GetAttribute("value").ShouldBe("80");
        Button(cut, "Make prize list").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "A make should show a toast and read the copies again")]
    public async Task Make_ShouldReload_WhenMade()
    {
        // Arrange
        var isMade = false;
        _answer = () => _responses.Ok(PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            publicCopy: isMade ? SavedPrizeListCopyResponseFactory.Create() : null));
        _api.Setup(api => api.MakePrizeListAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                isMade = true;
                return Task.FromResult(_responses.Ok(MadePrizeListResponseFactory.Create()));
            });
        var cut = Render();

        // Act
        await Button(cut, "Make prize list").ClickAsync();

        // Assert
        cut.Find(".pl-copies li").TextContent.ShouldContain("Made July 11 at 6:40 PM.");
        _toasts.Current.ShouldNotBeNull().Message.ShouldBe("Both copies were saved.");
    }

    [Fact(DisplayName = "A make that fails should say the last copy is kept")]
    public async Task Make_ShouldShowTheReason_WhenItFails()
    {
        // Arrange
        Answer(PrizeListResponseFactory.Create(savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc));
        _api.Setup(api => api.MakePrizeListAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<MadePrizeListResponse>(HttpStatusCode.BadRequest));
        var cut = Render();

        // Act
        await Button(cut, "Make prize list").ClickAsync();

        // Assert
        cut.Find("[role='alert']").TextContent.ShouldContain("The list could not be made. The last copy is kept.");
    }
}