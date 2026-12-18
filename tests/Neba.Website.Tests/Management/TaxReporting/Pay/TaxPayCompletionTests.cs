using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayCompletionTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    private void SetupCompleteOk()
        => _host.SetupComplete(() => Task.FromResult(_host.Ok(MarkTaxPayCompleteResponseFactory.Create())));

    [Fact(DisplayName = "With no warnings Mark complete should send at once with warnings not acknowledged, then reload pay")]
    public async Task Complete_ShouldSendFalse_WhenPageSeesNoWarnings()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))), _host.Ok(Completed(Payee(Pat, PatName, 4_800m))));
        SetupCompleteOk();
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        var (year, request) = _host.Completions.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        request.Year.ShouldBe(Year);
        request.Completion.AcknowledgeWarnings.ShouldBeFalse();
        cut.FindAll(Confirm).ShouldBeEmpty();
        _host.PayCalls.ShouldBe([Year, Year]);
        HeaderText(cut).ShouldContain("Complete");
    }

    [Fact(DisplayName = "A year with nobody paid should be markable without a warning")]
    public async Task Complete_ShouldSend_WhenNobodyIsPaid()
    {
        // Arrange
        SetupCompleteOk();
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        _host.Completions.ShouldHaveSingleItem().Request.Completion.AcknowledgeWarnings.ShouldBeFalse();
    }

    [Fact(DisplayName = "A count that is not final should open the warning dialog, name each tournament, and send nothing yet")]
    public async Task Complete_ShouldWarn_WhenCountIsNotFinal()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));
        SetupCompleteOk();
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        var text = Text(cut);
        text.ShouldContain("Mark pay complete with warnings?");
        text.ShouldContain("Count not final: 2 tournaments");
        text.ShouldContain("Fall Singles");
        text.ShouldContain("Baker Classic");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Marked amounts should open the warning dialog and say how many")]
    public async Task Complete_ShouldWarn_WhenAnAmountIsMarked()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m, changed: true), Payee(Tri, TriName, 3_150m))));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        Text(cut).ShouldContain("1 amount is marked");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Confirming the dialog should send with warnings acknowledged")]
    public async Task Complete_ShouldSendTrue_AfterConfirm()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));
        SetupCompleteOk();
        var cut = _host.Render();
        await ClickAsync(cut, CompleteButton);

        // Act
        await ConfirmAsync(cut);

        // Assert
        _host.Completions.ShouldHaveSingleItem().Request.Completion.AcknowledgeWarnings.ShouldBeTrue();
        cut.FindAll(Confirm).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Cancelling the dialog should send nothing and leave the year open")]
    public async Task Complete_ShouldSendNothing_WhenDialogIsCancelled()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));
        var cut = _host.Render();
        await ClickAsync(cut, CompleteButton);

        // Act
        await CancelDialogAsync(cut);

        // Assert
        _host.Completions.ShouldBeEmpty();
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "A 409 should reload both reads and never resend, and the next press should use what was reloaded")]
    public async Task Complete_ShouldReloadAndThenWarn_WhenAnyConflictHappens()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(Count(Line("Spring Open", 40))), _host.Ok(NotFinal()));
        var attempts = 0;
        _host.SetupComplete(() => ++attempts == 1
            ? _host.Responses.ProblemAsync<MarkTaxPayCompleteResponse>(
                HttpStatusCode.Conflict, "The count is not final or an amount is marked and the warnings were not acknowledged.")
            : Task.FromResult(_host.Ok(MarkTaxPayCompleteResponseFactory.Create())));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);
        var afterConflict = (Alerts: Alerts(cut), Sent: _host.Completions.Count);
        await ClickAsync(cut, CompleteButton);
        var openedDialog = Text(cut).Contains("Count not final: 2 tournaments", StringComparison.Ordinal);
        var sentBeforeConfirm = _host.Completions.Count;
        await ConfirmAsync(cut);

        // Assert
        afterConflict.Alerts.ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        afterConflict.Sent.ShouldBe(1);
        _host.PayCalls.ShouldBe([Year, LastYear, Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        openedDialog.ShouldBeTrue();
        sentBeforeConfirm.ShouldBe(1);
        _host.Completions.Select(sent => sent.Request.Completion.AcknowledgeWarnings).ShouldBe([false, true]);
    }

    [Fact(DisplayName = "Mark complete should be blocked, with the reason, when the entry count did not load")]
    public async Task Complete_ShouldBeBlocked_WhenCountDidNotLoad()
    {
        // Arrange
        _host.SetupCount(Year, _host.Responses.Failed<Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount.TaxPayEntryCountResponse>(
            HttpStatusCode.InternalServerError));
        var cut = _host.Render();
        var button = PageButton(cut, CompleteButton);

        // Act
        await button.ClickAsync(new());

        // Assert
        IsBlocked(button).ShouldBeTrue();
        cut.Find(BlockedReason).TextContent.ShouldBe("The entry count did not load.");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Mark complete should be blocked while an amount is typed and not saved")]
    public async Task Complete_ShouldBeBlocked_WhenPageIsDirty()
    {
        // Arrange
        var cut = _host.Render();
        await TypeAsync(cut, AddAmountInput, "1200");
        var button = PageButton(cut, CompleteButton);

        // Act
        await button.ClickAsync(new());

        // Assert
        IsBlocked(button).ShouldBeTrue();
        cut.Find(BlockedReason).TextContent.ShouldBe("Save or cancel your open amounts first.");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Mark complete should be blocked while a save is running")]
    public async Task Complete_ShouldBeBlocked_WhileASaveRuns()
    {
        // Arrange
        var removing = new TaskCompletionSource<IApiResponse>();
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m, version: 3))));
#pragma warning disable VSTHRD003 // The test completes this task itself.
        _host.SetupRemove(() => removing.Task);
#pragma warning restore VSTHRD003
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        var running = ConfirmAsync(cut);
        var button = PageButton(cut, CompleteButton);
        var blocked = IsBlocked(button);
        var reason = cut.Find(BlockedReason).TextContent;
        await cut.InvokeAsync(() => removing.SetResult(_host.Responses.Accepted()));
#pragma warning disable VSTHRD003
        await running;
#pragma warning restore VSTHRD003

        // Assert
        blocked.ShouldBeTrue();
        reason.ShouldBe("Wait for the save to finish.");
    }

    [Fact(DisplayName = "A complete year should say who and when, say it opens again on change, and offer no button")]
    public void Complete_ShouldShowStatusLine_WhenYearIsComplete()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(TaxPayResponseFactory.Create(
            year: Year,
            isComplete: true,
            completedByName: "Dana Reyes",
            completedAtUtc: new DateTimeOffset(2027, 1, 10, 3, 30, 0, TimeSpan.Zero),
            amounts: [Payee(Pat, PatName, 4_800m)])));

        // Act
        var cut = _host.Render();

        // Assert
        var text = Text(cut);
        text.ShouldContain("by Dana Reyes on Jan 9, 10:30 PM");
        text.ShouldContain("Changing an amount opens it again.");
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == CompleteButton);
    }

    [Theory(DisplayName = "A refused Mark complete should show the right words")]
    [InlineData(HttpStatusCode.Forbidden, NoPermissionText, TestDisplayName = "403")]
    [InlineData(HttpStatusCode.InternalServerError, MaybeSentText, TestDisplayName = "500")]
    public async Task Complete_ShouldShowError_WhenRefused(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupComplete(() => Task.FromResult(_host.Responses.Failed<MarkTaxPayCompleteResponse>(status)));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(expected, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, LastYear]);
    }
}
