using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxYearReadinessPanelTests : IDisposable
{
    private const string PanelId = "tax-readiness";

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TaxYearReadinessPanel> Render(
        EarningsLoadState state, TaxYearReadinessResponse? readiness, bool isOpen = true, Action? onRetry = null)
        => _ctx.Render<TaxYearReadinessPanel>(parameters => parameters
            .Add(p => p.Id, PanelId)
            .Add(p => p.IsOpen, isOpen)
            .Add(p => p.State, state)
            .Add(p => p.Readiness, readiness)
            .Add(p => p.OnRetry, onRetry ?? (() => { })));

    [Theory(DisplayName = "The panel should carry its id and start hidden until opened")]
    [InlineData(false, true, TestDisplayName = "Closed")]
    [InlineData(true, false, TestDisplayName = "Open")]
    public void Panel_ShouldHide_WhenClosed(bool isOpen, bool hidden)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, TaxYearReadinessResponseFactory.Create(), isOpen);

        // Assert
        var section = cut.Find("section");
        section.Id.ShouldBe(PanelId);
        section.GetAttribute("aria-label").ShouldBe("Readiness");
        section.HasAttribute("hidden").ShouldBe(hidden);
    }

    [Fact(DisplayName = "A ready year with no checks should say it is ready, with the fixed note, in a polite live region")]
    public void Panel_ShouldSayReady_WhenNoChecks()
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, TaxYearReadinessResponseFactory.Create(year: 2026));

        // Assert
        cut.Find(".ready-title .mgmt-pill-good").TextContent.ShouldBe("Ready");
        cut.Find(".ready-title b").TextContent.ShouldBe("2026 is ready to file");
        cut.FindAll("li.ready-check").ShouldBeEmpty();
        cut.Find(".ready-note").TextContent.ShouldBe("Readiness only matters when you file. You can view earnings at any time.");
        cut.Find("[role=status]").GetAttribute("aria-live").ShouldBe("polite");
    }

    [Theory(DisplayName = "A year that is not ready should count what blocks it, in singular or plural")]
    [InlineData(1, "1 thing keeps 2026 from being ready to file", TestDisplayName = "One")]
    [InlineData(2, "2 things keep 2026 from being ready to file", TestDisplayName = "Two")]
    public void Panel_ShouldCountBlockingChecks_WhenNotReady(int count, string title)
    {
        // Arrange
        string[] subjects = ["Spring Open", "Fall Classic"];
        var readiness = TaxYearReadinessResponseFactory.Create(year: 2026, checks:
            [.. subjects.Take(count).Select(subject =>
                ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: subject))]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        cut.Find(".ready-title .mgmt-pill-bad").TextContent.ShouldBe("Not ready");
        cut.Find(".ready-title b").TextContent.ShouldBe(title);
        cut.FindAll("li.ready-check").Count.ShouldBe(count);
    }

    [Fact(DisplayName = "A check should show its subject in bold before the API's message, and the message alone without one")]
    public void Check_ShouldShowSubjectAndMessage_WhenGiven()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.NoThreshold),
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: "Spring Open"),
        ]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        var checks = cut.FindAll("li.ready-check > div");
        checks[0].QuerySelector("b").ShouldBeNull();
        checks[0].TextContent.Trim().ShouldBe(ReadinessCheckResponseFactory.MessageFor(ReadinessCheckKindValues.NoThreshold));
        checks[1].QuerySelector("b")!.TextContent.ShouldBe("Spring Open");
        checks[1].TextContent.Trim().ShouldBe("Spring Open " + ReadinessCheckResponseFactory.MessageFor(ReadinessCheckKindValues.TournamentNotFinished));
    }

    [Fact(DisplayName = "Warnings should follow blocking checks, styled apart and named for screen readers")]
    public void Check_ShouldPutWarningsLast_WhenMixed()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale, subjectName: "Fall Series"),
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.ResultsNotRecorded, subjectName: "Spring Open"),
        ]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        var checks = cut.FindAll("li.ready-check");
        checks.Select(check => check.QuerySelector("b")!.TextContent).ShouldBe(["Spring Open", "Fall Series"]);
        checks.Select(check => check.ClassList.Contains("ready-check-warn")).ShouldBe([false, true]);
        checks[1].QuerySelector(".sr-only")!.TextContent.ShouldBe("Warning: ");
        checks[0].QuerySelector(".sr-only").ShouldBeNull();
        cut.Find(".ready-title b").TextContent.ShouldBe("1 thing keeps 2026 from being ready to file");
    }

    [Theory(DisplayName = "A year with only warnings should be ready and say how many warnings")]
    [InlineData(1, "Ready, with a warning", TestDisplayName = "One")]
    [InlineData(2, "Ready, with 2 warnings", TestDisplayName = "Two")]
    public void Panel_ShouldSayReadyWithWarnings_WhenOnlyWarnings(int count, string title)
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
            [.. Enumerable.Range(0, count).Select(_ => ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale))]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        cut.Find(".ready-title .mgmt-pill-warn").TextContent.ShouldBe(title);
        cut.FindAll(".mgmt-pill-bad").ShouldBeEmpty();
        cut.FindAll("li.ready-check-warn").Count.ShouldBe(count);
    }

    [Fact(DisplayName = "Each check should list its details in words, and leave out details with nothing to say")]
    public void Check_ShouldListDetails_PerKind()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.NoThreshold, details: [ReadinessDetailResponseFactory.Create()]),
            ReadinessCheckResponseFactory.Create(
                kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: "Spring Open",
                details: [ReadinessDetailResponseFactory.CreateTournamentEndDate(new DateOnly(2026, 6, 7))]),
            ReadinessCheckResponseFactory.Create(
                kind: ReadinessCheckKindValues.SkippedResultRows, subjectName: "Summer Classic",
                details:
                [
                    ReadinessDetailResponseFactory.CreateSkippedRow(legacyBowlerId: 204_512),
                    ReadinessDetailResponseFactory.CreateSkippedRow(legacyBowlerId: 204_513, reason: SkippedResultReason.DuplicateRows),
                ]),
        ]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        var checks = cut.FindAll("li.ready-check");
        checks[0].QuerySelector("ul.ready-details").ShouldBeNull();
        checks[1].QuerySelectorAll(".ready-details li").Select(line => line.TextContent).ShouldBe(["Ends Jun 7, 2026"]);
        checks[2].QuerySelectorAll(".ready-details li").Select(line => line.TextContent).ShouldBe(
        [
            "Software bowler 204512: No website bowler, 1 row, $150.00",
            "Doe, John: Duplicate rows, 2 rows, $150.00",
        ]);
    }

    [Theory(DisplayName = "Readiness that did not load should offer to try again")]
    [InlineData(EarningsLoadState.Failed, TestDisplayName = "Failed")]
    [InlineData(EarningsLoadState.Loaded, TestDisplayName = "Loaded with no body")]
    public async Task Panel_ShouldOfferRetry_WhenNotLoaded(EarningsLoadState state)
    {
        // Arrange
        var retries = 0;
        var cut = Render(state, readiness: null, onRetry: () => retries++);
        cut.Find(".ready-failed b").TextContent.ShouldBe("Could not load readiness.");

        // Act
        await cut.Find(".ready-failed button").ClickAsync(new MouseEventArgs());

        // Assert
        retries.ShouldBe(1);
        cut.FindAll(".ready-note").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Loading readiness should show nothing at first, then a named skeleton")]
    public void Panel_ShouldShowSkeleton_WhenLoading()
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loading, readiness: null);

        // Assert
        cut.Find("[role=status]").GetAttribute("aria-live").ShouldBe("polite");
        cut.WaitForElement("[aria-label='Loading readiness']");
    }
}
