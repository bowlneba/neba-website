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
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.SidePrizeFunds;

[UnitTest]
[Component("Website.Tournaments.Portal.SidePrizeFundWinnersPage")]
public sealed class SidePrizeFundWinnersPageTests : IDisposable
{
    private const string Id = SidePrizeFundIds.ValidTournamentId;
    private const string FundId = SidePrizeFundIds.ValidFundId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ISidePrizeFundsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();

    private SidePrizeFundResponse _fund = SidePrizeFundResponseFactory.Create();
    private bool _canSave = true;
    private int _teamSize = 1;
    private SaveSidePrizeFundWinnersRequest? _sent;

    public SidePrizeFundWinnersPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _api.Setup(api => api.ListAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Ok(
                SidePrizeFundsResponseFactory.Create(canSaveWinners: _canSave, teamSize: _teamSize, funds: [_fund]))));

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

    private IRenderedComponent<SidePrizeFundWinnersPage> Render()
        => _ctx.Render<SidePrizeFundWinnersPage>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.FundId, FundId));

    private void ExpectSave()
        => _api.Setup(api => api.SaveWinnersAsync(Id, FundId, It.IsAny<SaveSidePrizeFundWinnersRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string _, SaveSidePrizeFundWinnersRequest request, CancellationToken _) => _sent = request)
            .Returns(() => Task.FromResult<IApiResponse>(_responses.Accepted()));

    private static bool IsDirty(IRenderedComponent<SidePrizeFundWinnersPage> cut)
        => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    [Fact(DisplayName = "Before the results arrive the page should only say why")]
    public void Render_ShouldSayNotOpen()
    {
        // Arrange
        _canSave = false;

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Winners can be chosen once the tournament is completed");
        cut.FindAll("button.save-winners").ShouldBeEmpty();
    }

    [Fact(DisplayName = "When nobody can win the fund the page should say so and offer nothing to save")]
    public void Render_ShouldSayNobodyCanWin()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(eligible: [], winners: [], suggestions: []);

        // Act
        var cut = Render();

        // Assert
        cut.Find(".none").TextContent.ShouldBe("No bowler in the results can win this fund.");
        cut.FindAll("#add-winner").ShouldBeEmpty();
        cut.Find("button.save-winners").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Saved winners should show with what stays unpaid, not dirty")]
    public void Render_ShouldShowSaved()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(
            total: 600m, winners: [SidePrizeFundWinnerResponseFactory.Create(amount: 400m)]);

        // Act
        var cut = Render();

        // Assert
        cut.Find("td.finish").TextContent.ShouldBe("12th");
        cut.Find("[role=status]").TextContent.ShouldBe("Paying $400 of $600. $200 stays unpaid.");
        cut.Markup.ShouldNotContain("Suggested from the final standing.");
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Suggestions should fill an empty list and be saved as shown")]
    public async Task Save_ShouldSendSuggestions()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(
            suggestions: [SidePrizeFundWinnerResponseFactory.Create(isScholarship: true)]);
        ExpectSave();
        var cut = Render();
        cut.Markup.ShouldContain("Suggested from the final standing.");
        IsDirty(cut).ShouldBeTrue();

        // Act
        await cut.Find("button.save-winners").ClickAsync();

        // Assert
        var winner = _sent.ShouldNotBeNull().Winners.ShouldHaveSingleItem();
        winner.Amount.ShouldBe(600m);
        winner.IsScholarship.ShouldBeTrue();
    }

    [Fact(DisplayName = "A winner who no longer qualifies should hold back the save until removed")]
    public async Task Save_ShouldRefuseIneligible()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(
            winners: [SidePrizeFundWinnerResponseFactory.Create(bowlerId: "gone", isEligible: false)]);
        ExpectSave();
        var cut = Render();
        cut.Markup.ShouldContain("No longer qualifies.");
        await cut.Find("button.save-winners").ClickAsync();
        _sent.ShouldBeNull();

        // Act
        await cut.Find("button.link").ClickAsync();
        await cut.Find("button.save-winners").ClickAsync();

        // Assert
        _sent.ShouldNotBeNull().Winners.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An added winner should take the next place and need an amount")]
    public async Task Add_ShouldTakeNextPlace()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(
            winners: [SidePrizeFundWinnerResponseFactory.Create()],
            eligible:
            [
                SidePrizeFundBowlerResponseFactory.Create(),
                SidePrizeFundBowlerResponseFactory.Create(bowlerId: "second", name: "Jo Bennett", resultPlace: 3)
            ]);
        var cut = Render();
        var picker = cut.FindComponent<NebaAutocomplete<string, SidePrizeFundBowlerResponse>>();
        picker.Instance.Items.ShouldHaveSingleItem();

        // Act
        await cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync("second"));
        await cut.Find("button.save-winners").ClickAsync();

        // Assert
        cut.Find("input[aria-label='Jo Bennett place']").GetAttribute("value").ShouldBe("2");
        cut.Markup.ShouldContain("Enter a place and an amount for each winner.");
    }

    [Theory(DisplayName = "SMART should be offered only to a bowler who may take it")]
    [InlineData(true, 1, TestDisplayName = "May")]
    [InlineData(false, 0, TestDisplayName = "May not")]
    public void Render_ShouldOfferScholarship(bool mayTake, int expected)
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(
            winners: [SidePrizeFundWinnerResponseFactory.Create()],
            eligible: [SidePrizeFundBowlerResponseFactory.Create(mayTakeScholarship: mayTake)]);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("input[type=checkbox]").Count.ShouldBe(expected);
    }

    [Fact(DisplayName = "A bowler who cannot be judged should be named")]
    public void Render_ShouldNameUndecided()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(
            undecided: [SidePrizeFundBowlerResponseFactory.Create(name: "Sam Nodate")]);

        // Act
        var cut = Render();

        // Assert
        cut.Find("p.undecided").TextContent.ShouldContain("Sam Nodate has");
    }

    [Fact(DisplayName = "A refused save should show the API's reason")]
    public async Task Save_ShouldShowApiError()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(winners: [SidePrizeFundWinnerResponseFactory.Create()]);
        var refusal = await _responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Another save is running.");
        _api.Setup(api => api.SaveWinnersAsync(Id, FundId, It.IsAny<SaveSidePrizeFundWinnersRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(refusal));
        var cut = Render();

        // Act
        await cut.Find("button.save-winners").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Another save is running.");
    }

    [Fact(DisplayName = "Saving an empty list should leave it empty and not dirty")]
    public async Task Save_ShouldNotRefillSuggestions_WhenSavedEmpty()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(suggestions: [SidePrizeFundWinnerResponseFactory.Create()]);
        ExpectSave();
        var cut = Render();
        await cut.Find("button.link").ClickAsync();

        // Act
        await cut.Find("button.save-winners").ClickAsync();

        // Assert
        _sent.ShouldNotBeNull().Winners.ShouldBeEmpty();
        cut.FindAll("table.winners").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Suggested from the final standing.");
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A failed load should say why and load on Try again")]
    public async Task Load_ShouldOfferTryAgain()
    {
        // Arrange
        var failure = await _responses.ProblemAsync<SidePrizeFundsResponse>(HttpStatusCode.Conflict, "The funds cannot be read.");
        _api.SetupSequence(api => api.ListAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(failure)
            .ReturnsAsync(_responses.Ok(SidePrizeFundsResponseFactory.Create(canSaveWinners: true, funds: [_fund])));
        var cut = Render();
        cut.Markup.ShouldContain("The funds cannot be read.");

        // Act
        await cut.FindAll("button").Single(b => b.TextContent.Trim() == "Try again").ClickAsync();

        // Assert
        cut.FindAll("button.save-winners").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A team tournament should say it has no side prize funds")]
    public void Render_ShouldSayTeamsHaveNone()
    {
        // Arrange
        _teamSize = 2;

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Team tournaments have no side prize funds.");
        cut.FindAll("button.save-winners").ShouldBeEmpty();
    }

    [Fact(DisplayName = "An address for a fund that is gone should say so")]
    public void Render_ShouldSayFundGone()
    {
        // Arrange
        _fund = SidePrizeFundResponseFactory.Create(id: "01JZ8K3M4N5P6Q7R8S9T0V1W2Z");

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("That fund is no longer here.");
    }
}