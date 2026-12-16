using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management.TaxReporting.Filing;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.Filing.TaxFilingHost;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingPageActionTests : IDisposable
{
    private readonly TaxFilingHost _host = new();
    private readonly List<object?> _sent = [];

    public void Dispose() => _host.Dispose();

    private async Task<IApiResponse<T>> AnswerAsync<T>(HttpStatusCode status, T ok)
        where T : class
        => status switch
        {
            HttpStatusCode.OK => _host.Responses.Ok(ok),
            HttpStatusCode.Forbidden => await RecentCodeRefusalAsync<T>(),
            _ => await _host.Responses.ProblemAsync<T>(status, "The number of drafts has changed."),
        };

    // Each call takes the next status, then repeats the last, and records what was sent.
    private void SetupPrepare(params HttpStatusCode[] statuses)
    {
        var queue = new Queue<HttpStatusCode>(statuses);
        HttpStatusCode Next(object? sent)
        {
            _sent.Add(sent);
            return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
        }

        _host.Api.Setup(x => x.PrepareTaxReturnsAsync(Year, TaxFormValues.Misc1099, It.IsAny<PrepareTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int _, string _, PrepareTaxReturnsRequest request, CancellationToken _) => AnswerAsync(
                Next(request),
                PrepareTaxReturnsResponseFactory.Create() with { FilingId = FilingId, ReturnCount = 1 }));
    }

    private static Task ReasonAsync(IRenderedComponent<TaxFilingPage> cut, string name, string text)
        => cut.Find($"table input[aria-label='Reason for filing {name} without a verified address']")
            .InputAsync(new ChangeEventArgs { Value = text });

    private static bool IsDirty(IRenderedComponent<TaxFilingPage> cut)
        => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    [Fact(DisplayName = "A refusal for an old code should ask for one, then run Prepare again")]
    public async Task Prepare_ShouldRunAgain_WhenCodeIsAccepted()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate()]));
        _host.SetupCodePrompt();
        SetupPrepare(HttpStatusCode.Forbidden, HttpStatusCode.OK);
        _host.SetupFilings(_host.Responses.Ok(
            FilingResult(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running, TaxReturnStatusValues.Preparing)));
        var cut = _host.Render();

        // Act
        var sending = ClickAsync(cut, "Prepare 1 return");
        var gate = cut.FindComponent<RecentCodeGate>();
        await gate.WaitForAssertionAsync(() => gate.Find("#two-factor-code"));
        await gate.Find("#two-factor-code").InputAsync(new() { Value = "123456" });
        await gate.Find("form").SubmitAsync();
        await sending;

        // Assert
        _sent.Count.ShouldBe(2);
        _sent[1].ShouldBeSameAs(_sent[0]);
        _host.ReviewYears.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Closing the code prompt should change nothing and keep typed reasons")]
    public async Task Prepare_ShouldKeepReasons_WhenPromptIsClosed()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        _host.SetupCodePrompt();
        SetupPrepare(HttpStatusCode.Forbidden);
        var cut = _host.Render();
        await ReasonAsync(cut, "Smith, Pat", "Confirmed by phone.");

        // Act
        var sending = ClickAsync(cut, "Prepare 1 return");
        var gate = cut.FindComponent<RecentCodeGate>();
        await gate.WaitForAssertionAsync(() => gate.Find("#two-factor-code"));
        await gate.FindAll("button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync(new());
        await sending;

        // Assert
        _sent.Count.ShouldBe(1);
        _host.ReviewYears.Count.ShouldBe(1);
        IsDirty(cut).ShouldBeTrue();
        cut.Find(".tf [role=alert]").TextContent.ShouldContain("recent two-factor code");
    }

    [Fact(DisplayName = "Prepare should send a trimmed reason for each candidate that needs one, and no other")]
    public async Task Prepare_ShouldSendOnlyRequiredReasons()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true), Candidate(Lee, "Lane, Lee")]));
        SetupPrepare(HttpStatusCode.OK);
        var cut = _host.Render();
        var cleanBefore = IsDirty(cut);
        await ReasonAsync(cut, "Smith, Pat", "  Confirmed by phone.  ");
        var dirtyAfterTyping = IsDirty(cut);

        // Act
        await ClickAsync(cut, "Prepare 2 returns");

        // Assert
        var request = _sent.ShouldHaveSingleItem().ShouldBeOfType<PrepareTaxReturnsRequest>();
        request.Year.ShouldBe(Year);
        request.Form.ShouldBe(TaxFormValues.Misc1099);
        var reason = request.Preparation.OverrideReasons.ShouldHaveSingleItem();
        reason.BowlerId.ShouldBe(Pat);
        reason.Reason.ShouldBe("Confirmed by phone.");
        cleanBefore.ShouldBeFalse();
        dirtyAfterTyping.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Theory(DisplayName = "A missing reason should send nothing and say so")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Spaces")]
    public async Task Prepare_ShouldSendNothing_WhenReasonIsMissing(string typed)
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        SetupPrepare(HttpStatusCode.OK);
        var cut = _host.Render();
        await ReasonAsync(cut, "Smith, Pat", typed);

        // Act
        await ClickAsync(cut, "Prepare 1 return");

        // Assert
        _sent.ShouldBeEmpty();
        cut.Find("table .reason-cell [role=alert]").TextContent.ShouldBe("Enter a reason.");
    }

    [Theory(DisplayName = "A 409 or 422 should show the API's words, reload and keep typed reasons")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task Prepare_ShouldKeepReasonsAndReload_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        SetupPrepare(status);
        var cut = _host.Render();
        await ReasonAsync(cut, "Smith, Pat", "Confirmed by phone.");

        // Act
        await ClickAsync(cut, "Prepare 1 return");

        // Assert
        cut.Find(".tf [role=alert]").TextContent.ShouldContain("The number of drafts has changed.");
        cut.Find("table input.reason").GetAttribute("value").ShouldBe("Confirmed by phone.");
        _host.ReviewYears.Count.ShouldBe(2);
    }
}
