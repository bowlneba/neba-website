using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxYearReadinessPillTests : IDisposable
{
    private const string PanelId = "tax-readiness";

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TaxYearReadinessPill> Render(
        EarningsLoadState state, TaxYearReadinessResponse? readiness, bool isOpen = false, Action? onToggle = null)
        => _ctx.Render<TaxYearReadinessPill>(parameters => parameters
            .Add(p => p.State, state)
            .Add(p => p.Readiness, readiness)
            .Add(p => p.IsOpen, isOpen)
            .Add(p => p.PanelId, PanelId)
            .Add(p => p.OnToggle, onToggle ?? (() => { })));

    private static TaxYearReadinessResponse Readiness(int blocking, int warnings)
        => TaxYearReadinessResponseFactory.Create(checks:
        [
            .. Enumerable.Range(0, blocking).Select(_ => ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.ResultsNotRecorded)),
            .. Enumerable.Range(0, warnings).Select(_ => ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale)),
        ]);

    [Fact(DisplayName = "While readiness loads the pill should be a skeleton with words for screen readers")]
    public void Pill_ShouldShowSkeleton_WhenLoading()
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loading, readiness: null);

        // Assert
        cut.Find(".ready-pill-skeleton").GetAttribute("aria-hidden").ShouldBe("true");
        cut.Find(".sr-only").TextContent.ShouldBe("Readiness is loading");
        cut.FindAll(".mgmt-pill").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Readiness that did not load should say so on the pill")]
    [InlineData(EarningsLoadState.Failed, TestDisplayName = "Failed")]
    [InlineData(EarningsLoadState.Loaded, TestDisplayName = "Loaded with no body")]
    public void Pill_ShouldSayDidNotLoad_WhenNotLoaded(EarningsLoadState state)
    {
        // Arrange
        // Act
        var cut = Render(state, readiness: null);

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-bad").TextContent.ShouldBe("Readiness did not load");
    }

    [Theory(DisplayName = "A year that is not ready should count only its blocking checks, in singular or plural")]
    [InlineData(1, 0, "Not ready: 1 check", TestDisplayName = "One")]
    [InlineData(3, 0, "Not ready: 3 checks", TestDisplayName = "Several")]
    [InlineData(2, 1, "Not ready: 2 checks", TestDisplayName = "Warnings not counted")]
    public void Pill_ShouldCountBlockingChecks_WhenNotReady(int blocking, int warnings, string text)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, Readiness(blocking, warnings));

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-bad").TextContent.ShouldBe(text);
        cut.Find(".sr-only").TextContent.ShouldBe("Readiness: ");
    }

    [Theory(DisplayName = "A year with nothing blocking should be Ready, warnings or not")]
    [InlineData(0, TestDisplayName = "No checks")]
    [InlineData(2, TestDisplayName = "Only warnings")]
    public void Pill_ShouldSayReady_WhenNothingBlocks(int warnings)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, Readiness(0, warnings));

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-good").TextContent.ShouldBe("Ready");
        cut.FindAll(".mgmt-pill-bad").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A check with a severity the website does not know should count as blocking")]
    public void Pill_ShouldCountUnknownSeverity_AsBlocking()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks: [ReadinessCheckResponseFactory.Create(severity: "urgent")]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-bad").TextContent.ShouldBe("Not ready: 1 check");
    }

    [Theory(DisplayName = "The pill should be a button that names the panel and says whether it is open")]
    [InlineData(false, "false", "expand_more", TestDisplayName = "Closed")]
    [InlineData(true, "true", "expand_less", TestDisplayName = "Open")]
    public void Pill_ShouldExposeExpandedState_WhenRendered(bool isOpen, string expanded, string icon)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, Readiness(0, 0), isOpen);

        // Assert
        var button = cut.Find("button.ready-toggle");
        button.GetAttribute("type").ShouldBe("button");
        button.GetAttribute("aria-expanded").ShouldBe(expanded);
        button.GetAttribute("aria-controls").ShouldBe(PanelId);
        button.QuerySelector(".material-symbols-outlined")!.TextContent.ShouldBe(icon);
    }

    [Fact(DisplayName = "Clicking the pill should raise OnToggle")]
    public async Task Pill_ShouldRaiseToggle_WhenClicked()
    {
        // Arrange
        var toggles = 0;
        var cut = Render(EarningsLoadState.Loaded, Readiness(1, 0), onToggle: () => toggles++);

        // Act
        await cut.Find("button.ready-toggle").ClickAsync(new MouseEventArgs());

        // Assert
        toggles.ShouldBe(1);
    }
}
