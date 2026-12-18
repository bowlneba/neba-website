using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;


using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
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
    private const string DraftId = "01JSTR00000000000000000001";
    private const string FiledId = "01JSTR00000000000000000002";
    private const string AcceptedId = "01JSTR00000000000000000003";

    private readonly TaxFilingHost _host = new();
    private readonly List<object?> _sent = [];

    public void Dispose() => _host.Dispose();

    // Something for every action.
    private static FilingReviewResponse Everything()
        => Review(
            candidates: [Candidate()],
            returns:
            [
                Return(TaxReturnStatusValues.Prepared, Lee, "Drew, Dana", DraftId),
                Return(TaxReturnStatusValues.Filed, Sam, "Fay, Finn", FiledId) with { CanOrderMail = true },
                Return(TaxReturnStatusValues.Accepted, "01JSTX00000000000000000004", "Gale, Gus", AcceptedId) with { NeedsCorrection = true },
            ]);

    private async Task<IApiResponse<T>> AnswerAsync<T>(HttpStatusCode status, T ok)
        where T : class
        => status switch
        {
            HttpStatusCode.OK => _host.Responses.Ok(ok),
            HttpStatusCode.Forbidden => await RecentCodeRefusalAsync<T>(),
            _ => await _host.Responses.ProblemAsync<T>(status, "The number of drafts has changed."),
        };

    private async Task<IApiResponse> AnswerAsync(HttpStatusCode status)
        => status switch
        {
            HttpStatusCode.OK => _host.Responses.Accepted(),
            HttpStatusCode.Forbidden => await RecentCodeRefusalAsync<object>(),
            _ => await _host.Responses.ProblemWriteAsync(status, "The number of drafts has changed."),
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

    private HttpStatusCode Next(Queue<HttpStatusCode> queue, object? sent)
    {
        _sent.Add(sent);
        return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
    }

    // Each call takes the next status, then repeats the last, and records what was sent.
    private void SetupAction(string action, params HttpStatusCode[] statuses)
    {
        var queue = new Queue<HttpStatusCode>(statuses);
        var api = _host.Api;
        switch (action)
        {
            case "file":
                api.Setup(x => x.FileTaxReturnsAsync(Year, TaxFormValues.Misc1099, It.IsAny<FileTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
                    .Returns((int _, string _, FileTaxReturnsRequest request, CancellationToken _) => AnswerAsync(
                        Next(queue, request), FileTaxReturnsResponseFactory.Create() with { FilingId = FilingId }));
                break;
            case "discard":
                api.Setup(x => x.DiscardTaxReturnAsync(DraftId, It.IsAny<CancellationToken>()))
                    .Returns((string id, CancellationToken _) => AnswerAsync(Next(queue, id)));
                break;
            case "mail":
                api.Setup(x => x.OrderMailedCopyAsync(FiledId, It.IsAny<CancellationToken>()))
                    .Returns((string id, CancellationToken _) => AnswerAsync(Next(queue, id)));
                break;
            case "correct":
                api.Setup(x => x.MarkTaxReturnCorrectedAsync(AcceptedId, It.IsAny<CancellationToken>()))
                    .Returns((string id, CancellationToken _) => AnswerAsync(Next(queue, id)));
                break;
            default:
                api.Setup(x => x.DiscardTaxReturnDraftsAsync(Year, TaxFormValues.Misc1099, It.IsAny<CancellationToken>()))
                    .Returns((int _, string _, CancellationToken _) => AnswerAsync(Next(queue, "all")));
                break;
        }
    }

    private static Task ConfirmAsync(IRenderedComponent<TaxFilingPage> cut)
        => cut.Find("button.confirm-action-modal-confirm").ClickAsync(new());

    private static Task ClickLabelAsync(IRenderedComponent<TaxFilingPage> cut, string label)
        => cut.Find($"button[aria-label='{label}']").ClickAsync(new());

    private static Task TypeCountAsync(IRenderedComponent<TaxFilingPage> cut, string text)
        => cut.Find(".file-count input").InputAsync(new ChangeEventArgs { Value = text });

    // Returns the click that sends, not awaited, so a code prompt can be answered while it waits.
    private static async Task<Task> StartAsync(IRenderedComponent<TaxFilingPage> cut, string action)
    {
        await cut.Find("#filing-tab-" + action switch { "prepare" => 1, "mail" or "correct" => 3, _ => 2 })
            .ClickAsync(new());

        switch (action)
        {
            case "prepare":
                return ClickAsync(cut, "Prepare 1 return");
            case "file":
                await ClickAsync(cut, "File 1 return");
                await TypeCountAsync(cut, "1");
                break;
            case "discard":
                await ClickLabelAsync(cut, "Discard the draft for Drew, Dana");
                break;
            case "mail":
                await ClickLabelAsync(cut, "Mail a copy to Fay, Finn");
                break;
            case "correct":
                await ClickLabelAsync(cut, "Marked corrected: Gale, Gus");
                break;
            default:
                await ClickAsync(cut, "Discard all drafts");
                break;
        }

        return ConfirmAsync(cut);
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

    [Theory(DisplayName = "A refusal for an old code should ask for one, then run a draft action again")]
    [InlineData("file", TestDisplayName = "File")]
    [InlineData("discard", TestDisplayName = "Discard one")]
    [InlineData("discardAll", TestDisplayName = "Discard all")]
    [InlineData("mail", TestDisplayName = "Mail a copy")]
    [InlineData("correct", TestDisplayName = "Marked corrected")]
    public async Task DraftAction_ShouldRunAgain_WhenCodeIsAccepted(string action)
    {
        // Arrange
        _host.SetupReviews(Everything());
        _host.SetupCodePrompt();
        SetupAction(action, HttpStatusCode.Forbidden, HttpStatusCode.OK);
        _host.SetupFilings(_host.Responses.Ok(
            FilingResult(TaxFilingKindValues.File, TaxFilingStateValues.Running, TaxReturnStatusValues.Filing)));
        var cut = _host.Render();

        // Act
        var sending = await StartAsync(cut, action);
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

    [Fact(DisplayName = "While an action runs, the other actions should be disabled and the page say so")]
    public async Task Actions_ShouldBeDisabled_WhileOneRuns()
    {
        // Arrange
        _host.SetupReviews(Everything());
        var answer = new TaskCompletionSource<IApiResponse>();
        _host.Api.Setup(x => x.OrderMailedCopyAsync(FiledId, It.IsAny<CancellationToken>())).Returns(answer.Task);
        var cut = _host.Render();

        // Act
        var sending = await StartAsync(cut, "mail");

        // Assert
        cut.Find("button[aria-label='Mail a copy to Fay, Finn']").HasAttribute("disabled").ShouldBeTrue();
        cut.Find("button[aria-label='Marked corrected: Gale, Gus']").HasAttribute("disabled").ShouldBeTrue();
        cut.Markup.ShouldContain("Working. Please wait.");
        answer.SetResult(_host.Responses.Accepted());
        await sending;
    }

    [Theory(DisplayName = "Another refusal should say whether it may have gone through")]
    [InlineData(HttpStatusCode.NotFound, "That return is no longer there.", TestDisplayName = "Not found")]
    [InlineData(HttpStatusCode.InternalServerError, "It may or may not have gone through.", TestDisplayName = "Server error")]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many tries.", TestDisplayName = "Rate limited")]
    public async Task Discard_ShouldExplainFailure(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupReviews(Everything());
        SetupAction("discard", status);
        var cut = _host.Render();

        // Act
        await await StartAsync(cut, "discard");

        // Assert
        cut.Find(".tf [role=alert]").TextContent.ShouldContain(expected);
        _host.ReviewYears.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A permission refusal should say so and not reload")]
    public async Task Discard_ShouldSayNoPermission_WhenRefused()
    {
        // Arrange
        _host.SetupReviews(Everything());
        _host.Api.Setup(x => x.DiscardTaxReturnAsync(DraftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.FailedWrite(HttpStatusCode.Forbidden));
        var cut = _host.Render();

        // Act
        await await StartAsync(cut, "discard");

        // Assert
        cut.Find(".tf [role=alert]").TextContent.ShouldContain("You do not have permission to do this.");
        _host.ReviewYears.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "A done action should toast what happened")]
    [InlineData("discard", "The draft was discarded.", TestDisplayName = "Discard one")]
    [InlineData("discardAll", "The drafts were discarded.", TestDisplayName = "Discard all")]
    [InlineData("mail", "A mailed copy is ordered.", TestDisplayName = "Mail")]
    [InlineData("correct", "Marked as corrected.", TestDisplayName = "Corrected")]
    public async Task Action_ShouldToast_WhenDone(string action, string message)
    {
        // Arrange
        _host.SetupReviews(Everything());
        SetupAction(action, HttpStatusCode.OK);
        var cut = _host.Render();

        // Act
        await await StartAsync(cut, action);

        // Assert
        _host.Toasts.Current.ShouldNotBeNull().Message.ShouldBe(message);
    }

    [Fact(DisplayName = "A discard should send nothing when cancelled")]
    public async Task Confirmation_ShouldSendNothing_WhenCancelled()
    {
        // Arrange
        _host.SetupReviews(Everything());
        var cut = _host.Render();
        await cut.Find("#filing-tab-2").ClickAsync(new());
        await ClickLabelAsync(cut, "Discard the draft for Drew, Dana");

        // Act
        await cut.Find("button.confirm-action-modal-cancel").ClickAsync(new());

        // Assert
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        _host.ReviewYears.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "File should stay off until the typed number is the draft count")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData("1", false, TestDisplayName = "Too few")]
    [InlineData("3", false, TestDisplayName = "Too many")]
    [InlineData("two", false, TestDisplayName = "Words")]
    [InlineData(" 2 ", true, TestDisplayName = "Right, with spaces")]
    public async Task File_ShouldNeedTheCount(string typed, bool enabled)
    {
        // Arrange
        _host.SetupReviews(Review(returns:
        [
            Return(TaxReturnStatusValues.Prepared),
            Return(TaxReturnStatusValues.Prepared, Lee, "Lane, Lee", FiledId),
        ]));
        var cut = _host.Render();
        await ClickAsync(cut, "File 2 returns");

        // Act
        await TypeCountAsync(cut, typed);

        // Assert
        cut.Find("button.confirm-action-modal-confirm").HasAttribute("disabled").ShouldBe(!enabled);
    }

    [Fact(DisplayName = "File should send the typed count, and reopening should start empty")]
    public async Task File_ShouldSendExpectedCount()
    {
        // Arrange
        _host.SetupReviews(Everything());
        SetupAction("file", HttpStatusCode.OK);
        var cut = _host.Render();
        await ClickAsync(cut, "File 1 return");
        await TypeCountAsync(cut, "1");
        await cut.Find("button.confirm-action-modal-cancel").ClickAsync(new());
        await ClickAsync(cut, "File 1 return");
        var reopened = cut.Find(".file-count input").GetAttribute("value");
        await TypeCountAsync(cut, "1");

        // Act
        await ConfirmAsync(cut);

        // Assert
        reopened.ShouldBeNullOrEmpty();
        _sent.ShouldHaveSingleItem().ShouldBeOfType<FileTaxReturnsRequest>().Transmission.ExpectedCount.ShouldBe(1);
    }

    [Fact(DisplayName = "A required reason in the phone list should be marked required")]
    public void PhoneReason_ShouldBeMarkedRequired()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));

        // Act
        var cut = _host.Render();

        // Assert
        var label = cut.Find(".phone-reasons label");
        label.TextContent.ShouldContain("(required)");
        cut.Find("#" + label.GetAttribute("for")).TagName.ShouldBe("INPUT");
    }

    [Fact(DisplayName = "Prepare on the NEC page should call the NEC route")]
    public async Task Prepare_ShouldCallNecRoute_WhenFormIsNec()
    {
        // Arrange
        _host.SetupReviews(TaxFormValues.Nec1099, Review(form: TaxFormValues.Nec1099, candidates: [NecCandidate()]));
        _host.Api.Setup(x => x.PrepareTaxReturnsAsync(Year, TaxFormValues.Nec1099, It.IsAny<PrepareTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int _, string _, PrepareTaxReturnsRequest request, CancellationToken _) =>
            {
                _sent.Add(request);
                return AnswerAsync(HttpStatusCode.OK, PrepareTaxReturnsResponseFactory.Create() with { FilingId = FilingId, ReturnCount = 1 });
            });
        _host.SetupFilings(_host.Responses.Ok(FilingResult(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running, TaxReturnStatusValues.Preparing)));
        var cut = _host.Render("?year=2026&form=1099-nec");

        // Act
        await ClickAsync(cut, "Prepare 1 return");

        // Assert
        _sent.ShouldHaveSingleItem().ShouldBeOfType<PrepareTaxReturnsRequest>().Form.ShouldBe(TaxFormValues.Nec1099);
        _host.ReviewForms.ShouldAllBe(form => form == TaxFormValues.Nec1099);
    }

    [Fact(DisplayName = "The File dialog on the NEC page should name the form")]
    public async Task File_ShouldNameForm_InDialog()
    {
        // Arrange
        _host.SetupReviews(TaxFormValues.Nec1099, Review(form: TaxFormValues.Nec1099, returns: [NecReturn(TaxReturnStatusValues.Prepared)]));
        var cut = _host.Render("?year=2026&form=1099-nec");
        await cut.Find("#filing-tab-2").ClickAsync(new());

        // Act
        await ClickAsync(cut, "File 1 return");

        // Assert
        cut.Markup.ShouldContain("File 1 1099-NEC return for 2026?");
    }

    [Fact(DisplayName = "File and Discard all on the NEC page should call the NEC routes")]
    public async Task FileAndDiscardAll_ShouldCallNecRoutes_WhenFormIsNec()
    {
        // Arrange
        _host.SetupReviews(TaxFormValues.Nec1099, Review(form: TaxFormValues.Nec1099, returns: [NecReturn(TaxReturnStatusValues.Prepared)]));
        _host.Api.Setup(x => x.DiscardTaxReturnDraftsAsync(Year, TaxFormValues.Nec1099, It.IsAny<CancellationToken>()))
            .Returns((int _, string form, CancellationToken _) =>
            {
                _sent.Add(form);
                return AnswerAsync(HttpStatusCode.OK);
            });
        _host.Api.Setup(x => x.FileTaxReturnsAsync(Year, TaxFormValues.Nec1099, It.IsAny<FileTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int _, string _, FileTaxReturnsRequest request, CancellationToken _) =>
            {
                _sent.Add(request.Form);
                return AnswerAsync(HttpStatusCode.OK, FileTaxReturnsResponseFactory.Create() with { FilingId = FilingId });
            });
        _host.SetupFilings(_host.Responses.Ok(
            FilingResult(TaxFilingKindValues.File, TaxFilingStateValues.Running, TaxReturnStatusValues.Filing)));
        var cut = _host.Render("?year=2026&form=1099-nec");
        await cut.Find("#filing-tab-2").ClickAsync(new());

        // Act
        await ClickAsync(cut, "Discard all drafts");
        await ConfirmAsync(cut);
        await cut.Find("#filing-tab-2").ClickAsync(new());
        await ClickAsync(cut, "File 1 return");
        await TypeCountAsync(cut, "1");
        await ConfirmAsync(cut);

        // Assert
        _sent.ShouldBe([TaxFormValues.Nec1099, TaxFormValues.Nec1099]);
        _host.ReadinessYears.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An answer that arrives after the form changed should change nothing")]
    public async Task Action_ShouldIgnoreAnswer_WhenFormChanged()
    {
        // Arrange
        _host.SetupReviews(Everything());
        _host.SetupReviews(TaxFormValues.Nec1099, Review(form: TaxFormValues.Nec1099));
        var answer = new TaskCompletionSource<IApiResponse>();
        _host.Api.Setup(x => x.DiscardTaxReturnAsync(DraftId, It.IsAny<CancellationToken>())).Returns(answer.Task);
        var cut = _host.Render();
        var sending = await StartAsync(cut, "discard");

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management/tax/filing?year=2026&form=1099-nec"));
        answer.SetResult(_host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        await sending;

        // Assert
        _host.ReviewForms.ShouldBe([TaxFormValues.Misc1099, TaxFormValues.Nec1099]);
        cut.FindAll(".mgmt-note-bad").ShouldBeEmpty();
    }
}