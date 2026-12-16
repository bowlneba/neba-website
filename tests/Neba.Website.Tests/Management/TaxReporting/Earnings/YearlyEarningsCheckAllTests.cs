using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.CheckAllUnverifiedTins;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsCheckAllTests : IDisposable
{
    private const string Confirm = ".confirm-action-modal-confirm";

    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    private static AngleSharp.Dom.IElement CheckButton(IRenderedComponent<YearlyEarnings> cut)
        => cut.Find(".tin-work button");

    private void SetupCheckAll()
        => _host.Api.Setup(x => x.CheckAllUnverifiedTinsAsync(2026, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(CheckAllUnverifiedTinsResponseFactory.Create(queuedCount: 9)));

    [Fact(DisplayName = "The confirmation should name the threshold and the count read on click")]
    public async Task CheckAll_ShouldStateFreshCount_WhenClicked()
    {
        // Arrange
        _host.SetupCounts(12, 9);
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => CheckButton(cut).TextContent.Trim().ShouldBe("Check 12 bowlers"));

        // Act
        await CheckButton(cut).ClickAsync(new());

        // Assert
        cut.Markup.ShouldContain("2026 threshold of $2,000.00");
        cut.Markup.ShouldContain("9 bowlers will be sent to TaxBandits.");
        cut.Find(Confirm).TextContent.Trim().ShouldBe("Check 9 bowlers");
    }

    [Fact(DisplayName = "One unverified bowler should be worded in the singular")]
    public async Task Bar_ShouldUseSingular_WhenOne()
    {
        // Arrange
        _host.SetupCounts(1);

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => CheckButton(cut).TextContent.Trim().ShouldBe("Check 1 bowler"));
        var bar = cut.Find(".tin-work").TextContent;
        bar.ShouldContain("bowler at or over the $2,000.00 threshold");
        bar.ShouldNotContain("bowlers");
        bar.ShouldContain("is not checked with the IRS yet");
    }

    [Fact(DisplayName = "Without Tax.VerifyTin and nothing to check, the bar should say so")]
    public async Task Bar_ShouldSayNoneNeeded_WithoutPermission()
    {
        // Arrange
        _host.Auth.SetPolicies();
        _host.SetupCounts(0);

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".tin-work").TextContent.Trim().ShouldBe("No bowler over the threshold needs a check."));
    }

    [Fact(DisplayName = "A count that does not load should offer Try again, which reads it again")]
    public async Task Bar_ShouldOfferTryAgain_WhenCountFails()
    {
        // Arrange
        _host.Api.SetupSequence(x => x.GetYearlyEarningsCountsAsync(2026, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<YearlyEarningsCountsResponse>(System.Net.HttpStatusCode.InternalServerError))
            .ReturnsAsync(_host.Responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: 2026)));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find(".tin-work").TextContent.ShouldContain("could not be loaded"));

        // Act
        await CheckButton(cut).ClickAsync(new());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tin-work").TextContent.ShouldNotContain("could not be loaded"));
    }

    [Fact(DisplayName = "While the count loads the bar should say it is counting")]
    public async Task Bar_ShouldSayCounting_WhileCountLoads()
    {
        // Arrange
        var reply = new TaskCompletionSource<Refit.IApiResponse<YearlyEarningsCountsResponse>>();
        _host.Api.Setup(x => x.GetYearlyEarningsCountsAsync(2026, It.IsAny<CancellationToken>()))
            .Returns(reply.Task);

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".tin-work").TextContent.Trim().ShouldBe("Counting unverified bowlers..."));
    }

    [Fact(DisplayName = "Cancel should send nothing")]
    public async Task CheckAll_ShouldSendNothing_WhenCancelled()
    {
        // Arrange
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => CheckButton(cut));
        await CheckButton(cut).ClickAsync(new());

        // Act
        await cut.Find(".confirm-action-modal-cancel").ClickAsync(new());

        // Assert
        cut.FindAll(Confirm).ShouldBeEmpty();
        _host.Api.Verify(x => x.CheckAllUnverifiedTinsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Confirm should send once, say checks are running and re-read every minute")]
    public async Task CheckAll_ShouldSendOnceAndPoll_WhenConfirmed()
    {
        // Arrange
        SetupCheckAll();
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => CheckButton(cut));
        await CheckButton(cut).ClickAsync(new());

        // Act
        await cut.Find(Confirm).ClickAsync(new());
        var listCalls = _host.ListCalls.Count;
        _host.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        _host.Api.Verify(x => x.CheckAllUnverifiedTinsAsync(2026, It.IsAny<CancellationToken>()), Times.Once);
        cut.Find(".tin-work").TextContent.ShouldContain("Checks are running.");
        cut.FindAll(".tin-work button").ShouldBeEmpty();
        await cut.WaitForAssertionAsync(() => _host.ListCalls.Count.ShouldBe(listCalls + 1));
    }

    [Fact(DisplayName = "With nothing to check the button should be blocked and open nothing")]
    public async Task CheckAll_ShouldBeBlocked_WhenCountIsZero()
    {
        // Arrange
        _host.SetupCounts(0);
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => CheckButton(cut));

        // Act
        await CheckButton(cut).ClickAsync(new());

        // Assert
        CheckButton(cut).GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find(".blockable-reason").TextContent.ShouldBe("No bowler over the threshold needs a check.");
        cut.FindAll(Confirm).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Without Tax.VerifyTin there should be no check button")]
    public async Task CheckAll_ShouldBeHidden_WithoutPermission()
    {
        // Arrange
        _host.Auth.SetPolicies();

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tin-work").TextContent.ShouldContain("12"));
        cut.FindAll(".tin-work button").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed start should show an alert and keep the button")]
    public async Task CheckAll_ShouldShowAlert_WhenItFails()
    {
        // Arrange
        _host.Api.Setup(x => x.CheckAllUnverifiedTinsAsync(2026, It.IsAny<CancellationToken>()))
            .ReturnsAsync(await _host.Responses.ProblemAsync<CheckAllUnverifiedTinsResponse>(
                System.Net.HttpStatusCode.Conflict, "Already running."));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => CheckButton(cut));
        await CheckButton(cut).ClickAsync(new());

        // Act
        await cut.Find(Confirm).ClickAsync(new());

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain("Already running.");
        cut.FindAll(".tin-work button").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "After queuing, the bar should return to the count when none is left or after five reads")]
    [InlineData(1, "12,12,0", TestDisplayName = "Nothing left")]
    [InlineData(5, "12,12,3", TestDisplayName = "Five reads")]
    public async Task CheckAll_ShouldStopWaiting(int reads, string counts)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(counts);
        _host.SetupCounts([.. counts.Split(',').Select(int.Parse)]);
        SetupCheckAll();
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => CheckButton(cut));
        await CheckButton(cut).ClickAsync(new());
        await cut.Find(Confirm).ClickAsync(new());
        var countReads = CountReads();

        // Act
        for (var read = 1; read <= reads; read++)
        {
            cut.Find(".tin-work").TextContent.ShouldContain("Checks are running.");
            _host.Time.Advance(TimeSpan.FromSeconds(60));
            var expected = countReads + read;
            await cut.WaitForAssertionAsync(() => CountReads().ShouldBe(expected));
        }

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tin-work").TextContent.ShouldNotContain("Checks are running."));
    }

    private int CountReads()
        => _host.Api.Invocations.Count(call => call.Method.Name == nameof(ITaxReportingApi.GetYearlyEarningsCountsAsync));

    [Fact(DisplayName = "A refresh that leaves the shown page past the last should go to the last page")]
    public async Task Refresh_ShouldGoToLastPage_WhenPageNoLongerExists()
    {
        // Arrange
        var pending = TaxEarningsHost.Row() with { TinStatus = TinStatusValues.Pending };
        var totalItems = 26;
        _host.SetupLists((_, _, page) => Task.FromResult(_host.Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>(
                page == 1 || totalItems > 25 ? [pending] : [], totalItems: totalItems, pageNumber: page))));
        var cut = _host.Render("?year=2026&page=2");
        await cut.WaitForAssertionAsync(() => cut.FindAll(TaxEarningsHost.RowButton).ShouldNotBeEmpty());

        // Act
        totalItems = 25;
        _host.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Page.ShouldBe(1));
        _host.History.First().Options.ReplaceHistoryEntry.ShouldBeTrue();
    }
}
