using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Reports;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.Reports;

[UnitTest]
[Component("Website.Tournaments.Portal.ReportsPage")]
public sealed class ReportsPageTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;
    private const string Other = "01JX0000000000000000000899";

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _tournaments = new(MockBehavior.Strict);
    private readonly Mock<ITournamentReportsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();

    private Func<IApiResponse<CollectionResponse<TournamentReportResponse>>> _answer;
    private TournamentStatus _status = TournamentStatus.Completed;
    private int _teamSize = 1;

    public ReportsPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => Reports(TournamentReportResponseFactory.Create());

        _tournaments.Setup(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string id, CancellationToken _) => Task.FromResult(_responses.Ok(
                TournamentDetailResponseFactory.Create(id: id, status: _status, teamSize: _teamSize))));
        _api.Setup(api => api.ListFinalsReportsAsync(Id, It.IsAny<CancellationToken>()))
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

    [Fact(DisplayName = "A report that can print should show its version and a link that opens a new tab")]
    public void Render_ShouldShowPrintLink_WhenReportCanPrint()
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create(version: "Projected"));

        // Act
        var cut = Render();

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Reports");
        cut.FindAll("thead th").Select(th => th.TextContent).ShouldBe(["Report", "Print now", "Public copy"]);
        cut.Find("tbody th").TextContent.ShouldContain(TournamentReportResponseFactory.ValidDescription);
        cut.Find(".report-badge").TextContent.ShouldBe("Projected");
        cut.Find(".report-badge").ClassList.ShouldContain("report-badge--early");
        var print = cut.Find("a[target='_blank']");
        print.GetAttribute("href").ShouldBe($"/tournaments/{Id}/portal/reports/cut-sheet/print");
        print.TextContent.ShouldContain("Cut Sheet, opens in a new tab");
        cut.FindAll("td[data-heading]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A report that cannot print should show the reason in place of the link and badge")]
    public void Render_ShouldShowTheReason_WhenReportCannotPrint()
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create(
            cannotPrintReason: "Every squad must be scored first.", saveNote: "Saved when the tournament is completed."));

        // Act
        var cut = Render();

        // Assert
        cut.Find("tbody td").TextContent.Trim().ShouldBe("Every squad must be scored first.");
        cut.FindAll("a[target='_blank']").ShouldBeEmpty();
        cut.FindAll(".report-badge").ShouldBeEmpty();
        cut.Find("td[data-heading='Public copy']").TextContent.Trim().ShouldBe("Saved when the tournament is completed.");
    }

    [Fact(DisplayName = "Each warning should show under the print link")]
    public void Render_ShouldShowEachWarning()
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create(warnings: ["First warning.", "Second warning."]));

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".report-warning > span:last-child").Select(span => span.TextContent)
            .ShouldBe(["First warning.", "Second warning."]);
    }

    [Fact(DisplayName = "A saved copy should link to its file, and say when it is out of date")]
    public void Render_ShouldLinkTheSavedCopy()
    {
        // Arrange
        var saved = SavedReportResponseFactory.Create(
            outdatedAtUtc: SavedReportResponseFactory.ValidSavedAtUtc.AddHours(1));
        _answer = () => Reports(TournamentReportResponseFactory.Create(canSave: true, savedCopy: saved));

        // Act
        var cut = Render();

        // Assert
        var link = cut.Find("td[data-heading] a");
        link.GetAttribute("href").ShouldBe($"/tournaments/{Id}/artifacts/{saved.ArtifactId}/file");
        link.TextContent.ShouldContain("Saved Jul 11, 2027 6:40 PM");
        cut.Find("td[data-heading]").TextContent.ShouldContain("A new copy is being made.");
    }

    [Fact(DisplayName = "A load that fails should say so and offer to try again")]
    public void Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        var failing = true;
        _answer = () => failing
            ? _responses.Failed<CollectionResponse<TournamentReportResponse>>(HttpStatusCode.BadRequest)
            : Reports(TournamentReportResponseFactory.Create());
        var cut = Render();
        cut.Markup.ShouldContain("Unable to Load");

        // Act
        failing = false;
        cut.Find("button.neba-btn-secondary").Click();

        // Assert
        cut.FindAll("tbody tr").ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A permission removed since sign-in should show No Access")]
    public void Render_ShouldShowNoAccess_WhenTheApiRefuses()
    {
        // Arrange
        _answer = () => _responses.Failed<CollectionResponse<TournamentReportResponse>>(HttpStatusCode.Forbidden);

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("No Access");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A cancelled tournament should say it has no reports")]
    public void Render_ShouldSayThereAreNone_WhenCancelled()
    {
        // Arrange
        _status = TournamentStatus.Cancelled;

        // Act
        var cut = Render();

        // Assert
        cut.Find(".reports-none").TextContent.ShouldBe("This tournament was cancelled, so it has no reports.");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A team tournament should say reports are not available yet")]
    public void Render_ShouldSayNotYet_WhenTeamTournament()
    {
        // Arrange
        _teamSize = 2;

        // Act
        var cut = Render();

        // Assert
        cut.Find(".reports-none").TextContent.ShouldBe("Reports for team tournaments are not available yet.");
    }

    [Fact(DisplayName = "Changing tournament should show only the new one, even when the first answer comes late")]
    public async Task Render_ShouldDropTheLateAnswer_WhenTheTournamentChanges()
    {
        // Arrange
        var late = new TaskCompletionSource<IApiResponse<CollectionResponse<TournamentReportResponse>>>();
        _api.Setup(api => api.ListFinalsReportsAsync(Id, It.IsAny<CancellationToken>())).Returns(late.Task);
        _api.Setup(api => api.ListFinalsReportsAsync(Other, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Reports(TournamentReportResponseFactory.Create(name: "New")));
        var cut = Render();

        // Act
        cut.Render(parameters => parameters.Add(page => page.Id, Other));
        await cut.InvokeAsync(() => late.SetResult(Reports(TournamentReportResponseFactory.Create(name: "Old"))));

        // Assert
        cut.Find(".report-name").TextContent.ShouldBe("New");
    }

    [Theory(DisplayName = "A report that may be saved should offer to, named for the report")]
    [InlineData(false, "Save public copy", "Save public copy of Cut Sheet", TestDisplayName = "No copy yet")]
    [InlineData(true, "Remake", "Remake Cut Sheet", TestDisplayName = "A copy is saved")]
    public void Render_ShouldOfferToSave(bool hasCopy, string text, string name)
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create(
            canSave: true, savedCopy: hasCopy ? SavedReportResponseFactory.Create() : null));

        // Act
        var cut = Render();

        // Assert
        var button = cut.Find("tbody button");
        button.TextContent.ShouldBe(text);
        button.GetAttribute("aria-label").ShouldBe(name);
        cut.Markup.Contains("Anyone can open the saved copy", StringComparison.Ordinal).ShouldBe(!hasCopy);
    }

    [Fact(DisplayName = "A save should disable its own button only, then show a toast and the new copy")]
    public async Task Save_ShouldReloadTheList_WhenSaved()
    {
        // Arrange
        var save = new TaskCompletionSource<IApiResponse<SavedReportResponse>>();
        var isSaved = false;
        _answer = () => Reports(
            TournamentReportResponseFactory.Create(canSave: true, savedCopy: isSaved ? SavedReportResponseFactory.Create() : null),
            TournamentReportResponseFactory.Create("bracket", "Match Play Bracket", canSave: true));
        _api.Setup(api => api.SaveFinalsReportAsync(Id, "cut-sheet", It.IsAny<CancellationToken>())).Returns(save.Task);
        var cut = Render();

        // Act
        var click = cut.Find("tbody button").ClickAsync();

        // Assert
        var buttons = cut.FindAll("tbody button");
        buttons[0].TextContent.ShouldBe("Saving");
        buttons[0].HasAttribute("disabled").ShouldBeTrue();
        buttons[1].HasAttribute("disabled").ShouldBeFalse();

        isSaved = true;
        await cut.InvokeAsync(() => save.SetResult(_responses.Ok(SavedReportResponseFactory.Create())));
        await click;

        cut.Find("tbody button").TextContent.ShouldBe("Remake");
        cut.Find("tbody button").HasAttribute("disabled").ShouldBeFalse();
        _toasts.Current.ShouldNotBeNull().Message.ShouldBe("Cut Sheet saved.");
    }

    [Theory(DisplayName = "A save that fails should say why in the row")]
    [InlineData(HttpStatusCode.Conflict, "Every squad must be scored first.", TestDisplayName = "Refused")]
    [InlineData(HttpStatusCode.BadRequest, "The copy could not be saved. Try again.", TestDisplayName = "Failed")]
    public async Task Save_ShouldShowTheReason_WhenItFails(HttpStatusCode status, string expected)
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create(canSave: true));
        var refusal = await _responses.ProblemAsync<SavedReportResponse>(status, "Every squad must be scored first.");
        _api.Setup(api => api.SaveFinalsReportAsync(Id, "cut-sheet", It.IsAny<CancellationToken>())).ReturnsAsync(refusal);
        var cut = Render();

        // Act
        await cut.Find("tbody button").ClickAsync();

        // Assert
        cut.Find("[role='alert'] span:last-child").TextContent.ShouldBe(expected);
        cut.Find("tbody button").HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "The round list and the box should set what the print link asks for")]
    public void Recap_ShouldFollowTheRoundAndTheBox()
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create("finals-recap-sheet", "Finals Recap Sheet", rounds:
        [
            ReportRoundResponseFactory.Create(16, "Round of 16", sheetCount: 8, undeterminedCount: 0),
            ReportRoundResponseFactory.Create(8, "Round of 8", sheetCount: 4, undeterminedCount: 1),
            ReportRoundResponseFactory.Create(4, "Round of 4", sheetCount: 2, undeterminedCount: 2)
        ]));
        const string print = $"/tournaments/{Id}/portal/reports/finals-recap-sheet/print";

        // Act
        var cut = Render();

        // Assert
        cut.Find("a[target='_blank']").GetAttribute("href").ShouldBe(print + "?round=16");
        cut.Find("[role='status']").TextContent.ShouldBe("8 sheets");
        cut.FindAll("input[type='checkbox']").ShouldBeEmpty();

        cut.Find("select").Change("8");
        cut.Find("[role='status']").TextContent.ShouldBe("4 sheets, 1 not yet determined");
        cut.Find("input[type='checkbox']").HasAttribute("checked").ShouldBeTrue();
        cut.Find("input[type='checkbox']").Change(false);
        cut.Find("a[target='_blank']").GetAttribute("href").ShouldBe(print + "?round=8&includeUndetermined=false");
        cut.Find("a[target='_blank']").TextContent.ShouldContain("Finals Recap Sheet, Round of 8, opens in a new tab");

        cut.Find("select").Change("4");
        cut.Find("input[type='checkbox']").HasAttribute("checked").ShouldBeTrue();
        cut.Find("input[type='checkbox']").Change(false);
        cut.FindAll("a[target='_blank']").ShouldBeEmpty();
        cut.Markup.ShouldContain("No sheet in this round is determined yet.");
    }

    [Fact(DisplayName = "A tournament that fails to load should say so")]
    public void Render_ShouldSayUnableToLoad_WhenTheTournamentFails()
    {
        // Arrange
        _tournaments.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(_responses.Failed<TournamentDetailResponse>(HttpStatusCode.BadRequest)));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A list that fails to reload after a save should replace the table with the alert")]
    public async Task Save_ShouldShowTheAlert_WhenTheReloadFails()
    {
        // Arrange
        var failing = false;
        _answer = () => failing
            ? _responses.Failed<CollectionResponse<TournamentReportResponse>>(HttpStatusCode.BadRequest)
            : Reports(TournamentReportResponseFactory.Create(canSave: true));
        _api.Setup(api => api.SaveFinalsReportAsync(Id, "cut-sheet", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(SavedReportResponseFactory.Create()));
        var cut = Render();
        failing = true;

        // Act
        await cut.Find("tbody button").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A save refused for want of permission should show No Access")]
    public async Task Save_ShouldShowNoAccess_WhenTheApiRefuses()
    {
        // Arrange
        _answer = () => Reports(TournamentReportResponseFactory.Create(canSave: true));
        _api.Setup(api => api.SaveFinalsReportAsync(Id, "cut-sheet", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<SavedReportResponse>(HttpStatusCode.Forbidden));
        var cut = Render();

        // Act
        await cut.Find("tbody button").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("No Access");
        cut.FindAll("table").ShouldBeEmpty();
    }

    private IApiResponse<CollectionResponse<TournamentReportResponse>> Reports(params TournamentReportResponse[] reports)
        => _responses.Ok(new CollectionResponse<TournamentReportResponse> { Items = reports });

    private IRenderedComponent<ReportsPage> Render()
        => _ctx.Render<ReportsPage>(parameters => parameters.Add(page => page.Id, Id));
}