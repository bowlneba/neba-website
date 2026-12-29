using System.Net;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.SideCuts.ListSideCuts;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.GetTournamentSideCuts;
using Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.SideCuts")]
public sealed class SideCutsTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;
    private const string Women = "01JX0000000000000000000901";
    private const string SuperSenior = "01JX0000000000000000000902";
    private const string Senior = "01JX0000000000000000000903";

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toastService = new();
    private SetTournamentSideCutsRequest? _saved;

    public SideCutsTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        SetupTournament();
        _api.Setup(api => api.ListSideCutsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(Definitions()));
        SetupChosen((Women, 1, 7), (SuperSenior, 2, 7), (Senior, 3, 7));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
        _toastService.Dispose();
    }

    [Fact(DisplayName = "The page should list the side cuts by priority and say who goes where")]
    public void Render_ShouldShowTheSideCuts()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        RowNames(cut).ShouldBe(["Women", "Super Senior", "Senior"]);
        cut.FindAll(".who").Select(line => line.TextContent).ShouldBe(["Female bowlers", "60 and over", "50 and over"]);
        Preview(cut).ShouldBe(
        [
            ("Woman, under 50", "Women"), ("Woman, 50 to 59", "Women"), ("Woman, 60 and over", "Women"),
            ("Man, under 50", "No side cut"), ("Man, 50 to 59", "Senior"), ("Man, 60 and over", "Super Senior")
        ]);
        Guard(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A side cut only men fit should say so under its name")]
    public void Render_ShouldSayMaleBowlers_WhenOnlyMenFit()
    {
        // Arrange
        _api.Setup(api => api.ListSideCutsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(ListSideCutsResponseFactory.Create(
                sideCuts: [SideCutResponseFactory.Create(Women, "Men", "#9298FB", 1)],
                profiles:
                [
                    SideCutProfileResponseFactory.Create("Female", sideCutIds: []),
                    SideCutProfileResponseFactory.Create("Male", sideCutIds: [Women])
                ])));
        SetupChosen((Women, 1, 7));

        // Act
        var cut = Render();

        // Assert
        cut.Find("tbody .who").TextContent.ShouldBe("Male bowlers");
    }

    [Fact(DisplayName = "A side cut ticked should go after the last one with the starting ratio")]
    public async Task Choose_ShouldAddAfterTheLast()
    {
        // Arrange
        SetupChosen((Women, 1, 9));
        var cut = Render();

        // Act
        await CheckBox(cut, "Senior").ChangeAsync(new ChangeEventArgs { Value = true });

        // Assert
        RowNames(cut).ShouldBe(["Women", "Senior", "Super Senior"]);
        Select(cut, "Senior priority").GetAttribute("value").ShouldBe("2");
        Ratio(cut, "Senior ratio").GetAttribute("value").ShouldBe("7");
        Guard(cut).ShouldBeTrue();
    }

    [Fact(DisplayName = "A side cut ticked again should keep its ratio, and every list should offer its number")]
    public async Task Choose_ShouldKeepTheRatio_WhenTickedAgain()
    {
        // Arrange
        SetupChosen((Women, 1, 10), (SuperSenior, 2, 7), (Senior, 3, 7));
        var cut = Render();
        await CheckBox(cut, "Women").ChangeAsync(new ChangeEventArgs { Value = false });

        // Act
        await CheckBox(cut, "Women").ChangeAsync(new ChangeEventArgs { Value = true });

        // Assert
        Ratio(cut, "Women ratio").GetAttribute("value").ShouldBe("10");
        Select(cut, "Senior priority").QuerySelectorAll("option").Length.ShouldBe(4);
    }

    [Fact(DisplayName = "A side cut unticked should leave the tournament")]
    public async Task Choose_ShouldRemove_WhenUnticked()
    {
        // Arrange
        var cut = Render();

        // Act
        await CheckBox(cut, "Women").ChangeAsync(new ChangeEventArgs { Value = false });

        // Assert
        RowNames(cut).ShouldBe(["Super Senior", "Senior", "Women"]);
        cut.FindAll("tr.off").ShouldHaveSingleItem().TextContent.ShouldContain("Not in this tournament");
        Preview(cut)[0].ShouldBe(("Woman, under 50", "No side cut"));
    }

    [Fact(DisplayName = "Combining should take the pool's ratio, and a ratio change should cover the pool")]
    public async Task Priority_ShouldCombineAndShareTheRatio()
    {
        // Arrange
        SetupChosen((Women, 1, 7), (SuperSenior, 2, 9), (Senior, 3, 5));
        var cut = Render();

        // Act
        await Select(cut, "Senior priority").ChangeAsync(new ChangeEventArgs { Value = "2" });
        var taken = Ratio(cut, "Ratio for Super Senior and Senior").GetAttribute("value");
        await Ratio(cut, "Ratio for Super Senior and Senior").ChangeAsync(new ChangeEventArgs { Value = "6" });
        await cut.Find(".side-cuts-save").ClickAsync();

        // Assert
        taken.ShouldBe("9");
        _saved!.SideCuts.Select(input => (input.SideCutId, input.Priority, input.Ratio))
            .ShouldBe([(Women, 1, 7), (SuperSenior, 2, 6), (Senior, 2, 6)]);
    }

    [Fact(DisplayName = "Passing through a pool should leave each side cut its own ratio")]
    public async Task Priority_ShouldRestoreOwnRatios_WhenLeavingAPool()
    {
        // Arrange
        SetupChosen((Women, 1, 7), (SuperSenior, 2, 9), (Senior, 3, 5));
        var cut = Render();

        // Act
        await Select(cut, "Senior priority").ChangeAsync(new ChangeEventArgs { Value = "2" });
        await Select(cut, "Senior priority").ChangeAsync(new ChangeEventArgs { Value = "3" });

        // Assert
        Ratio(cut, "Senior ratio").GetAttribute("value").ShouldBe("5");
        Ratio(cut, "Super Senior ratio").GetAttribute("value").ShouldBe("9");
    }

    [Fact(DisplayName = "The preview should follow the priorities and name a combined pool")]
    public async Task Priority_ShouldChangeWhoGoesWhere()
    {
        // Arrange
        var cut = Render();

        // Act
        await Select(cut, "Senior priority").ChangeAsync(new ChangeEventArgs { Value = "1" });

        // Assert
        Preview(cut)[4].ShouldBe(("Man, 50 to 59", "Senior (combined)"));
        Preview(cut)[5].ShouldBe(("Man, 60 and over", "Senior (combined)"));
    }

    [Fact(DisplayName = "A side cut no one can reach should be warned about")]
    public void Render_ShouldWarn_WhenASideCutWillNeverHaveAnyone()
    {
        // Arrange
        SetupChosen((Senior, 1, 7), (SuperSenior, 2, 7));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Super Senior will never have anyone");
        cut.Markup.ShouldContain("Everyone in it goes to Senior first.");
    }

    [Theory(DisplayName = "A tournament that is over should show its side cuts and change nothing")]
    [InlineData("Completed", "completed", TestDisplayName = "Completed")]
    [InlineData("Truncated", "truncated", TestDisplayName = "Truncated")]
    [InlineData("Cancelled", "cancelled", TestDisplayName = "Cancelled")]
    public void Render_ShouldLock_WhenTheTournamentIsOver(string status, string shown)
    {
        // Arrange
        SetupTournament(status: status);

        // Act
        var cut = Render();

        // Assert
        cut.Find(".locked").TextContent.ShouldBe($"This tournament is {shown}, so its side cuts cannot change.");
        cut.FindAll("input, select").ShouldAllBe(control => control.HasAttribute("disabled"));
        cut.FindAll(".side-cuts-save").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A team tournament should show one line, even when the side cuts cannot be read")]
    public void Render_ShouldSayThereAreNone_WhenTeam()
    {
        // Arrange
        SetupTournament(teamSize: 2);
        _api.Setup(api => api.ListSideCutsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Failed<ListSideCutsResponse>(HttpStatusCode.NotFound));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Team tournaments have no side cuts.");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A side cut list that cannot be read should show the load error")]
    public void Render_ShouldShowError_WhenSideCutsCannotBeRead()
    {
        // Arrange
        _api.Setup(api => api.ListSideCutsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Failed<ListSideCutsResponse>(HttpStatusCode.NotFound));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Theory(DisplayName = "A ratio outside 1 to 100 should not be saved")]
    [InlineData("", TestDisplayName = "Blank")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("101", TestDisplayName = "Over 100")]
    public async Task Save_ShouldRefuse_WhenARatioIsInvalid(string typed)
    {
        // Arrange
        var cut = Render();
        await Ratio(cut, "Women ratio").ChangeAsync(new ChangeEventArgs { Value = typed });

        // Act
        await cut.Find(".side-cuts-save").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("The ratio for Women must be a number from 1 to 100.");
        Ratio(cut, "Women ratio").GetAttribute("aria-invalid").ShouldBe("true");
        _saved.ShouldBeNull();
        Guard(cut).ShouldBeTrue();
    }

    [Fact(DisplayName = "Saving should send the ticked side cuts and leave the page clean")]
    public async Task Save_ShouldSendTheTickedSideCuts()
    {
        // Arrange
        var cut = Render();
        await CheckBox(cut, "Super Senior").ChangeAsync(new ChangeEventArgs { Value = false });

        // Act
        await cut.Find(".side-cuts-save").ClickAsync();

        // Assert
        _saved!.Id.ShouldBe(Id);
        _saved.SideCuts.Select(input => input.SideCutId).ShouldBe([Women, Senior]);
        Guard(cut).ShouldBeFalse();
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Title.ShouldBe("Side Cuts Saved");
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
    }

    [Fact(DisplayName = "A tournament that cannot be read should show the load error")]
    public void Render_ShouldShowError_WhenTheTournamentCannotBeRead()
    {
        // Arrange
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Failed<TournamentDetailResponse>(HttpStatusCode.NotFound));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
    }

    [Fact(DisplayName = "Chosen side cuts that cannot be read should show the load error")]
    public void Render_ShouldShowError_WhenTheChosenSideCutsCannotBeRead()
    {
        // Arrange
        _api.Setup(api => api.GetTournamentSideCutsAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Failed<CollectionResponse<TournamentSideCutResponse>>(HttpStatusCode.NotFound));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A refused save should show why and keep the change")]
    public async Task Save_ShouldShowError_WhenTheApiRefuses()
    {
        // Arrange
        var refusal = await _responses.ProblemWriteAsync(HttpStatusCode.Conflict, "The tournament is finished.");
        _api.Setup(api => api.SetTournamentSideCutsAsync(Id, It.IsAny<SetTournamentSideCutsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(refusal);
        var cut = Render();
        await CheckBox(cut, "Women").ChangeAsync(new ChangeEventArgs { Value = false });

        // Act
        await cut.Find(".side-cuts-save").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Not Saved");
        cut.Markup.ShouldContain("The tournament is finished.");
        Guard(cut).ShouldBeTrue();
    }

    [Fact(DisplayName = "A chosen side cut that is no longer active should be named before a save removes it")]
    public void Render_ShouldWarn_WhenAChosenSideCutIsNoLongerActive()
    {
        // Arrange
        SetupChosen(("01000000000000000000000099", 1, 7));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain($"{TournamentSideCutResponseFactory.ValidName} is no longer active");
    }

    [Fact(DisplayName = "A ticked side cut that fits no kind of bowler should say no one fits it")]
    public void Render_ShouldSayNoOneFits_WhenNoProfileHoldsTheSideCut()
    {
        // Arrange
        _api.Setup(api => api.ListSideCutsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(ListSideCutsResponseFactory.Create(
                sideCuts: [SideCutResponseFactory.Create(Senior, "Senior", "#FBF592", 3)],
                profiles: [SideCutProfileResponseFactory.Create("Male", maximumAge: 49, sideCutIds: [])])));
        SetupChosen((Senior, 1, 7));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("No one fits it.");
    }

    [Fact(DisplayName = "A finished tournament should name a side cut that is no longer active")]
    public void Render_ShouldNameAnInactiveSideCut_WhenFinished()
    {
        // Arrange
        SetupTournament("Completed");
        SetupChosen(("01JX0000000000000000000999", 1, 7));

        // Act
        var cut = Render();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.ShouldContain($"It also had {TournamentSideCutResponseFactory.ValidName}. That side cut is no longer active"));
    }

    [Fact(DisplayName = "A new tournament ID on the same page loads that tournament")]
    public void Render_ShouldLoadAgain_WhenTournamentIdChanges()
    {
        // Arrange
        const string other = "01JX0000000000000000000999";
        SetupTournament();
        SetupChosen();
        _api.Setup(api => api.GetTournamentAsync(other, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(TournamentDetailResponseFactory.Create(teamSize: 2)));
        _api.Setup(api => api.GetTournamentSideCutsAsync(other, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(new CollectionResponse<TournamentSideCutResponse> { Items = [] }));
        var cut = Render();

        // Act
        cut.Render(parameters => parameters.Add(page => page.Id, other));

        // Assert
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Team tournaments have no side cuts."));
    }

    private IRenderedComponent<SideCuts> Render()
        => _ctx.Render<SideCuts>(parameters => parameters.Add(page => page.Id, Id));

    private void SetupTournament(string status = "Scheduled", int teamSize = 1)
        => _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(TournamentDetailResponseFactory.Create(
                status: TournamentStatus.FromName(status), teamSize: teamSize)));

    private void SetupChosen(params (string SideCutId, int Priority, int Ratio)[] chosen)
    {
        _api.Setup(api => api.GetTournamentSideCutsAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _responses.Ok(new CollectionResponse<TournamentSideCutResponse>
            {
                Items = [.. chosen.Select(c => TournamentSideCutResponseFactory.Create(c.SideCutId, c.Priority, c.Ratio))]
            }));
        _api.Setup(api => api.SetTournamentSideCutsAsync(Id, It.IsAny<SetTournamentSideCutsRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, SetTournamentSideCutsRequest, CancellationToken>((_, request, _) => _saved = request)
            .ReturnsAsync(() => _responses.Accepted());
    }

    private static ListSideCutsResponse Definitions() => ListSideCutsResponseFactory.Create(
        sideCuts:
        [
            SideCutResponseFactory.Create(Women, "Women", "#F9A6D8", 1),
            SideCutResponseFactory.Create(SuperSenior, "Super Senior", "#9298FB", 2),
            SideCutResponseFactory.Create(Senior, "Senior", "#FBF592", 3)
        ],
        profiles:
        [
            SideCutProfileResponseFactory.Create("Female", maximumAge: 49, sideCutIds: [Women]),
            SideCutProfileResponseFactory.Create("Female", 50, 59, [Women, Senior]),
            SideCutProfileResponseFactory.Create("Female", 60, sideCutIds: [Women, SuperSenior, Senior]),
            SideCutProfileResponseFactory.Create("Male", maximumAge: 49, sideCutIds: []),
            SideCutProfileResponseFactory.Create("Male", 50, 59, [Senior]),
            SideCutProfileResponseFactory.Create("Male", 60, sideCutIds: [SuperSenior, Senior])
        ]);

    private static string[] RowNames(IRenderedComponent<SideCuts> cut)
        => [.. cut.FindAll("tbody .name").Select(name => name.TextContent.Trim())];

    private static List<(string, string)> Preview(IRenderedComponent<SideCuts> cut)
        => [.. cut.FindAll(".preview li").Select(item =>
            (item.QuerySelector("span")!.TextContent.Trim(), item.QuerySelector("strong")!.TextContent.Trim()))];

    private static IElement CheckBox(IRenderedComponent<SideCuts> cut, string name)
        => cut.FindAll("tbody .name").Single(label => label.TextContent.Trim() == name).QuerySelector("input")!;

    private static IElement Select(IRenderedComponent<SideCuts> cut, string label) => cut.Find($"select[aria-label='{label}']");

    private static IElement Ratio(IRenderedComponent<SideCuts> cut, string label) => cut.Find($"input[aria-label='{label}']");

    private static bool Guard(IRenderedComponent<SideCuts> cut) => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;
}