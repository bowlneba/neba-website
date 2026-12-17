using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Filing;

using static Neba.Website.Tests.Management.TaxReporting.Filing.TaxFilingHost;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingPagePollingTests : IDisposable
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(3);

    private readonly TaxFilingHost _host = new();

    public void Dispose() => _host.Dispose();

    [Theory(DisplayName = "A queued or running filing should be picked up, show progress and reload when done")]
    [InlineData(TaxFilingStateValues.Queued, TestDisplayName = "Queued")]
    [InlineData(TaxFilingStateValues.Running, TestDisplayName = "Running")]
    public async Task Poll_ShouldShowProgressThenSummary(string state)
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, state)),
            Review(
                returns: [Return(TaxReturnStatusValues.Prepared)],
                latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Completed)));
        _host.SetupFilings(
            _host.Responses.Ok(FilingResult(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running,
                TaxReturnStatusValues.Preparing, TaxReturnStatusValues.Prepared)),
            _host.Responses.Ok(FilingResult(TaxFilingKindValues.Prepare, TaxFilingStateValues.Completed,
                TaxReturnStatusValues.Error, TaxReturnStatusValues.Prepared)));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => cut.Find(".progress").TextContent.ShouldContain("1 of 2 done"));
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".progress").ShouldBeEmpty());

        // Assert
        cut.Find("p.mgmt-note[role=status]").TextContent.ShouldBe("1 prepared, 1 had errors.");
        cut.Find("[role=tab][aria-selected=true] b").TextContent.ShouldBe("Check and file");
        _host.FilingCalls.ShouldBe(2);
    }

    [Fact(DisplayName = "A filing that fails should show why, from the reloaded review")]
    public async Task Poll_ShouldShowFailure_WhenFilingFails()
    {
        // Arrange
        var draft = Return(TaxReturnStatusValues.Prepared);
        _host.SetupReviews(
            Review(returns: [draft], latest: Latest(TaxFilingKindValues.File, TaxFilingStateValues.Running)),
            Review(returns: [draft], latest: Latest(TaxFilingKindValues.File, TaxFilingStateValues.Failed, TaxFilingFailureValues.NoCredit)));
        _host.SetupFilings(_host.Responses.Ok(
            FilingResult(TaxFilingKindValues.File, TaxFilingStateValues.Failed, TaxReturnStatusValues.Prepared)));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tf [role=alert]").TextContent.ShouldContain("Some may already have been sent."));
        cut.FindAll(".progress").ShouldBeEmpty();
    }

    [Theory(DisplayName = "An unknown result should show only while a return is still waiting on it")]
    [InlineData(TaxReturnStatusValues.Filing, true, TestDisplayName = "Still waiting")]
    [InlineData(TaxReturnStatusValues.Filed, false, TestDisplayName = "Settled")]
    public void Failure_ShouldHide_WhenNothingWaitsOnIt(string status, bool shown)
    {
        // Arrange
        _host.SetupReviews(Review(
            returns: [Return(status)],
            latest: Latest(TaxFilingKindValues.File, TaxFilingStateValues.Failed, TaxFilingFailureValues.ResultUnknown)));

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(".tf .mgmt-note-bad").Count.ShouldBe(shown ? 1 : 0);
    }

    [Fact(DisplayName = "A missed poll should be tried again")]
    public void Poll_ShouldRetry_AfterAnError()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)));
        _host.SetupFilings(_host.Responses.Failed<TaxFilingResponse>(HttpStatusCode.InternalServerError));
        _host.Render();

        // Act
        // A failed poll renders nothing, so wait on the call count and not on a render.
        _host.Time.Advance(Tick);
        var first = SpinWait.SpinUntil(() => _host.FilingCalls == 1, TimeSpan.FromSeconds(5));
        _host.Time.Advance(Tick);
        var second = SpinWait.SpinUntil(() => _host.FilingCalls == 2, TimeSpan.FromSeconds(5));

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
    }

    [Fact(DisplayName = "A filing that is gone should stop the watch and reload")]
    public async Task Poll_ShouldStop_WhenFilingIsGone()
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)),
            Review(candidates: [Candidate()]));
        _host.SetupFilings(_host.Responses.Failed<TaxFilingResponse>(HttpStatusCode.NotFound));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => _host.ReviewYears.Count.ShouldBe(2));
        _host.Time.Advance(TimeSpan.FromMinutes(1));

        // Assert
        _host.FilingCalls.ShouldBe(1);
    }

    [Theory(DisplayName = "Leaving the year or the page should stop the watch")]
    [InlineData(true, TestDisplayName = "Another year")]
    [InlineData(false, TestDisplayName = "Page removed")]
    public async Task Poll_ShouldStop_WhenPageMovesOn(bool changeYear)
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)),
            Review(candidates: [Candidate()]));
        _host.SetupFilings(_host.Responses.Ok(
            FilingResult(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running, TaxReturnStatusValues.Preparing)));
        var cut = _host.Render();
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => _host.FilingCalls.ShouldBe(1));

        // Act
        if (changeYear)
        {
            await cut.InvokeAsync(() => _host.Navigation.NavigateTo(TaxFilingModule.Href(2025)));
        }
        else
        {
            await _host.Ctx.DisposeComponentsAsync();
        }

        _host.Time.Advance(TimeSpan.FromMinutes(1));

        // Assert
        _host.FilingCalls.ShouldBe(1);
    }

    [Theory(DisplayName = "The summary should count only returns that were filed or prepared")]
    [InlineData(TaxFilingKindValues.File, TaxReturnStatusValues.Filed, TaxReturnStatusValues.Prepared, "1 filed, 1 not filed.", TestDisplayName = "File")]
    [InlineData(TaxFilingKindValues.Prepare, TaxReturnStatusValues.Prepared, TaxReturnStatusValues.Discarded, "1 prepared, 1 not prepared.", TestDisplayName = "Prepare")]
    public async Task Poll_ShouldNotCountUnfinishedReturns(string kind, string done, string left, string expected)
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(kind, TaxFilingStateValues.Running)),
            Review(returns: [Return(TaxReturnStatusValues.Prepared)], latest: Latest(kind, TaxFilingStateValues.Completed)));
        _host.SetupFilings(_host.Responses.Ok(FilingResult(kind, TaxFilingStateValues.Completed, done, left)));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("p.mgmt-note[role=status]").TextContent.ShouldBe(expected));
    }
}
