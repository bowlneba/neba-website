using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Lineage;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.Lineage;

[UnitTest]
[Component("Website.Tournaments.Portal.LineagePage")]
public sealed class LineagePageTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _tournaments = new(MockBehavior.Strict);
    private readonly Mock<ILineageApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();

    private Func<IApiResponse<LineageResponse>> _answer;
    private TournamentStatus _status = TournamentStatus.Scheduled;

    public LineagePageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => _responses.Ok(LineageResponseFactory.Create());

        _tournaments.Setup(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string id, CancellationToken _) => Task.FromResult(_responses.Ok(
                TournamentDetailResponseFactory.Create(id: id, status: _status))));
        _api.Setup(api => api.GetLineageAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_answer()));

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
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

    private IRenderedComponent<LineagePage> Render()
        => _ctx.Render<LineagePage>(parameters => parameters.Add(page => page.Id, Id));

    private static AngleSharp.Dom.IElement Save(IRenderedComponent<LineagePage> cut)
        => cut.FindAll("button").Single(button => button.TextContent.Trim() == "Save amounts");

    // The amount boxes in page order: rate, donation, then finals games when it can be typed.
    private static void Type(IRenderedComponent<LineagePage> cut, int box, string text)
        => cut.FindAll("input.neba-input")[box].Input(text);

    private static string Line(IRenderedComponent<LineagePage> cut, string label)
        => cut.FindAll(".ln-lines tr")
            .Single(row => row.QuerySelector("th")!.TextContent == label)
            .QuerySelector("td")!.TextContent;

    private void Answer(LineageResponse response) => _answer = () => _responses.Ok(response);

    private List<SetLineageAmountsRequest> CaptureSaves()
    {
        var sent = new List<SetLineageAmountsRequest>();
        _api.Setup(api => api.SetLineageAmountsAsync(Id, It.IsAny<SetLineageAmountsRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, SetLineageAmountsRequest request, CancellationToken _) => sent.Add(request))
            .Returns(Task.FromResult(_responses.Accepted()));

        return sent;
    }

    [Fact(DisplayName = "A final statement should show the figures and the Final badge")]
    public void Render_ShouldShowStatement_WhenFinal()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.Find(".ln-badge").TextContent.ShouldBe("Final");
        Line(cut, "Total games").ShouldBe("560");
        Line(cut, "Lineage rate").ShouldBe("$3.50");
        Line(cut, "Total to center").ShouldBe("$1,910.00");
        cut.Find(".ln-paper-sub").TextContent.ShouldNotBeEmpty();
        Save(cut).HasAttribute("disabled").ShouldBeTrue();
        cut.FindAll("input.neba-input").Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A statement with projected games should say so and mark the squad")]
    public void Render_ShouldShowEstimate_WhenProjected()
    {
        // Arrange
        Answer(LineageResponseFactory.Create(
            teams: 40, finalsSource: "Projected", finalistCount: 32, isFinal: false,
            squads: [LineageResponseFactory.Squad(source: "Projected")]));

        // Act
        var cut = Render();

        // Assert
        cut.Find(".ln-badge").TextContent.ShouldBe("Estimate");
        Line(cut, "Finals games (projected, 32 finalists)").ShouldBe("62");
        Line(cut, "Teams").ShouldBe("40");
        cut.Find("tr.ln-projected td").TextContent.ShouldEndWith("(projected)");
    }

    [Fact(DisplayName = "Missing figures should show as a dash, and no squads as a sentence")]
    public void Render_ShouldShowDashes_WhenFiguresMissing()
    {
        // Arrange
        Answer(LineageResponseFactory.Create(
            lineageRate: null, qualifyingGames: null, finalsGames: null, isFinal: false, squads: []));

        // Act
        var cut = Render();

        // Assert
        Line(cut, "Total games").ShouldBe(LineageView.Dash);
        Line(cut, "Total to center").ShouldBe(LineageView.Dash);
        cut.Markup.ShouldContain("This tournament has no squads yet.");
    }

    [Fact(DisplayName = "An emptied donation should be saved as none, and the statement read again")]
    public void Save_ShouldSendNoDonation_WhenEmptied()
    {
        // Arrange
        var sent = CaptureSaves();
        var cut = Render();
        Type(cut, 1, "");

        // Act
        Save(cut).Click();

        // Assert
        var amounts = sent.ShouldHaveSingleItem().Amounts;
        amounts.LineageRate.ShouldBe(3.50m);
        amounts.TrophyDonation.ShouldBeNull();
        _api.Verify(api => api.GetLineageAsync(Id, It.IsAny<CancellationToken>()), Times.Exactly(2));
        Save(cut).HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Typed finals games should be offered and sent only when typing is allowed")]
    public void Save_ShouldSendTypedFinals_WhenAllowed()
    {
        // Arrange
        Answer(LineageResponseFactory.Create(typedFinalsGames: 40, finalsSource: "Typed", canTypeFinalsGames: true));
        var sent = CaptureSaves();
        var cut = Render();
        Type(cut, 2, "48");

        // Act
        Save(cut).Click();

        // Assert
        sent.ShouldHaveSingleItem().Amounts.TypedFinalsGames.ShouldBe(48);
    }

    [Theory(DisplayName = "Text that is not a number should be refused without a call")]
    [InlineData(0, "50,00", TestDisplayName = "Rate")]
    [InlineData(1, "-5", TestDisplayName = "Donation")]
    [InlineData(2, "4.5", TestDisplayName = "Finals games")]
    public void Save_ShouldRefuse_WhenNotANumber(int box, string text)
    {
        // Arrange
        Answer(LineageResponseFactory.Create(canTypeFinalsGames: true));
        var cut = Render();
        Type(cut, box, text);

        // Act
        Save(cut).Click();

        // Assert
        cut.Markup.ShouldContain("Enter numbers only.");
        _api.Verify(api => api.SetLineageAmountsAsync(
            It.IsAny<string>(), It.IsAny<SetLineageAmountsRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A failed save should keep the typed amounts and say it was not saved")]
    public void Save_ShouldShowError_WhenItFails()
    {
        // Arrange
        _api.Setup(api => api.SetLineageAmountsAsync(Id, It.IsAny<SetLineageAmountsRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(_responses.FailedWrite(HttpStatusCode.InternalServerError)));
        var cut = Render();
        Type(cut, 0, "4");

        // Act
        Save(cut).Click();

        // Assert
        cut.Markup.ShouldContain("Not saved. Try again.");
        cut.FindAll("input.neba-input")[0].GetAttribute("value").ShouldBe("4");
        Save(cut).HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "A cancelled tournament should have no statement and ask the API for none")]
    public void Render_ShouldSayCancelled_WhenCancelled()
    {
        // Arrange
        _status = TournamentStatus.Cancelled;

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("This tournament was cancelled");
        _api.Verify(api => api.GetLineageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A refused read should say access was lost")]
    public void Render_ShouldSayRefused_WhenForbidden()
    {
        // Arrange
        _answer = () => _responses.Failed<LineageResponse>(HttpStatusCode.Forbidden);

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("You no longer have access to the lineage statement.");
    }

    [Fact(DisplayName = "A failed read should offer another try")]
    public void Render_ShouldOfferRetry_WhenReadFails()
    {
        // Arrange
        _answer = () => _responses.Failed<LineageResponse>(HttpStatusCode.InternalServerError);
        var cut = Render();
        _answer = () => _responses.Ok(LineageResponseFactory.Create());

        // Act
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Try again").Click();

        // Assert
        cut.Find(".ln-badge").TextContent.ShouldBe("Final");
    }

    private static AngleSharp.Dom.IElement? Named(IRenderedComponent<LineagePage> cut, string selector, string text)
        => cut.FindAll(selector).SingleOrDefault(element => element.TextContent.Trim() == text);

    private static AngleSharp.Dom.IElement Official(IRenderedComponent<LineagePage> cut)
        => Named(cut, "button", "Make official")!;

    private List<MakeLineageOfficialRequest> CaptureMakes()
    {
        var sent = new List<MakeLineageOfficialRequest>();
        _api.Setup(api => api.MakeLineageOfficialAsync(Id, It.IsAny<MakeLineageOfficialRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, MakeLineageOfficialRequest request, CancellationToken _) => sent.Add(request))
            .Returns(Task.FromResult(_responses.Accepted()));

        return sent;
    }

    private static LineageResponse Estimate()
        => LineageResponseFactory.Create(
            finalsSource: "Projected", finalistCount: 32, isFinal: false,
            squads: [LineageResponseFactory.Squad(source: "Projected")]);

    [Fact(DisplayName = "A final statement should be made official at once, with the squad choice")]
    public void Official_ShouldSendAtOnce_WhenFinal()
    {
        // Arrange
        var sent = CaptureMakes();
        var cut = Render();
        cut.Find("input[type=checkbox]").Change(true);

        // Act
        Official(cut).Click();

        // Assert
        var request = sent.ShouldHaveSingleItem();
        request.AcceptsProjected.ShouldBeFalse();
        request.IncludeSquads.ShouldBeTrue();
    }

    [Fact(DisplayName = "An estimate should warn first, and send that projected games are accepted")]
    public void Official_ShouldWarnFirst_WhenEstimate()
    {
        // Arrange
        Answer(Estimate());
        var sent = CaptureMakes();
        var cut = Render();
        Official(cut).Click();
        sent.ShouldBeEmpty();
        cut.Markup.ShouldContain("This statement includes projected games");

        // Act
        Named(cut, "button", "Make official anyway")!.Click();

        // Assert
        sent.ShouldHaveSingleItem().AcceptsProjected.ShouldBeTrue();
    }

    [Fact(DisplayName = "A conflict for games that became projected should read again and warn")]
    public async Task Official_ShouldReloadAndWarn_WhenConflict()
    {
        // Arrange
        var conflict = await _responses.ProblemWriteAsync(HttpStatusCode.Conflict, "The games changed.");
        _api.Setup(api => api.MakeLineageOfficialAsync(Id, It.IsAny<MakeLineageOfficialRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(conflict));
        var cut = Render();
        Answer(Estimate());

        // Act
        await Official(cut).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("The games changed.");
        cut.Find(".ln-badge").TextContent.ShouldBe("Estimate");
        Named(cut, "button", "Make official anyway").ShouldNotBeNull();
    }

    [Theory(DisplayName = "Make official should be off with its reason")]
    [InlineData(false, true, true, "Set and save the lineage rate first.", TestDisplayName = "No rate")]
    [InlineData(true, false, true, "The tournament has no number of games per squad.", TestDisplayName = "No games per squad")]
    [InlineData(true, true, false, "Enter and save the finals games first.", TestDisplayName = "No finals games")]
    public void Official_ShouldBeOff_WhenSomethingIsMissing(bool hasRate, bool hasQualifying, bool hasFinals, string reason)
    {
        // Arrange
        Answer(LineageResponseFactory.Create(
            lineageRate: hasRate ? 3.50m : null,
            qualifyingGames: hasQualifying ? 498 : null,
            finalsGames: hasFinals ? 62 : null,
            isFinal: false));

        // Act
        var cut = Render();

        // Assert
        Official(cut).HasAttribute("disabled").ShouldBeTrue();
        cut.Find("#ln-why").TextContent.ShouldBe(reason);
    }

    [Fact(DisplayName = "Unsaved amounts should turn off print and make official")]
    public void Edit_ShouldTurnOffPrintAndOfficial()
    {
        // Arrange
        var cut = Render();
        Named(cut, "a", "Print")!.GetAttribute("href")!.ShouldEndWith("/lineage/print?includeSquads=false");

        // Act
        Type(cut, 0, "4");

        // Assert
        Named(cut, "a", "Print").ShouldBeNull();
        Named(cut, "button", "Print")!.HasAttribute("disabled").ShouldBeTrue();
        Official(cut).HasAttribute("disabled").ShouldBeTrue();
        cut.Find("#ln-why").TextContent.ShouldBe("Save the amounts before you print or make it official.");
    }

    [Fact(DisplayName = "Typed finals games should be dropped once the website can work them out")]
    public void Save_ShouldDropTypedFinals_WhenTypingIsNotAllowed()
    {
        // Arrange
        Answer(LineageResponseFactory.Create(typedFinalsGames: 40, canTypeFinalsGames: false));
        var sent = CaptureSaves();
        var cut = Render();
        Type(cut, 0, "4");

        // Act
        Save(cut).Click();

        // Assert
        sent.ShouldHaveSingleItem().Amounts.TypedFinalsGames.ShouldBeNull();
    }

    [Fact(DisplayName = "The amount boxes should be off while a save runs")]
    public void Save_ShouldTurnOffBoxes_WhileSaving()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _api.Setup(api => api.SetLineageAmountsAsync(Id, It.IsAny<SetLineageAmountsRequest>(), It.IsAny<CancellationToken>()))
            .Returns(pending.Task);
        var cut = Render();
        Type(cut, 0, "4");

        // Act
        Save(cut).Click();

        // Assert
        cut.FindAll("input.neba-input").ShouldAllBe(box => box.HasAttribute("disabled"));
        pending.SetResult(_responses.Accepted());
        cut.WaitForAssertion(() => cut.FindAll("input.neba-input[disabled]").ShouldBeEmpty());
    }

    [Fact(DisplayName = "A refused save should say access was lost")]
    public void Save_ShouldSayRefused_WhenForbidden()
    {
        // Arrange
        _api.Setup(api => api.SetLineageAmountsAsync(Id, It.IsAny<SetLineageAmountsRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(_responses.FailedWrite(HttpStatusCode.Forbidden)));
        var cut = Render();
        Type(cut, 0, "4");

        // Act
        Save(cut).Click();

        // Assert
        cut.Markup.ShouldContain("You no longer have access to the lineage statement.");
    }

    [Fact(DisplayName = "A failed make should say so and not read again")]
    public void Official_ShouldShowError_WhenItFails()
    {
        // Arrange
        _api.Setup(api => api.MakeLineageOfficialAsync(Id, It.IsAny<MakeLineageOfficialRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(_responses.FailedWrite(HttpStatusCode.InternalServerError)));
        var cut = Render();

        // Act
        Official(cut).Click();

        // Assert
        cut.Markup.ShouldContain("The statement could not be made. Try again.");
        _api.Verify(api => api.GetLineageAsync(Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A tournament that cannot load should say so")]
    public void Render_ShouldSayUnable_WhenTournamentFails()
    {
        // Arrange
        _tournaments.Setup(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(_responses.Failed<TournamentDetailResponse>(HttpStatusCode.InternalServerError)));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
    }
}