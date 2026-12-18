using System.Globalization;
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Pay;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayEditRemoveTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    // Pat 4,800 (version 3); Tri 3,150 (version 5) with a filed 1099-NEC; Devon 2,400 (version 2) who has died.
    private static TaxPayResponse Rows()
        => PayOf(
            Payee(Pat, PatName, 4_800m, version: 3),
            Payee(Tri, TriName, 3_150m, version: 5, returnStatus: TaxReturnStatusValues.Filed),
            Payee(Devon, DevonName, 2_400m, version: 2, deceased: true));

    private IRenderedComponent<TaxPayPage> RenderRows()
    {
        _host.SetupPay(Year, _host.Ok(Rows()));
        return _host.Render();
    }

    [Fact(DisplayName = "Edit should open the row's amount in an input and send nothing")]
    public async Task Edit_ShouldOpenInput_WithSavedAmount()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await ClickRowAsync(cut, PatName, "Edit");

        // Assert
        decimal.Parse(AmountValue(cut, PatName), CultureInfo.InvariantCulture).ShouldBe(4_800m);
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Saving an edit should send the row's version and the new amount, reload pay and the count and say Saved")]
    public async Task Edit_ShouldSendVersion_ThenReload()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Rows()), _host.Ok(PayOf(Payee(Pat, PatName, 5_000m, version: 4))));
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");
        var countReads = _host.CountCalls.Count;

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        var (year, bowlerId, request) = _host.Saves.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        bowlerId.ShouldBe(Pat);
        request.Pay.Amount.ShouldBe(5_000m);
        request.Pay.ExpectedVersion.ShouldBe(3u);
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.Count.ShouldBe(countReads + 1);
        Row(cut, PatName).TextContent.ShouldContain("$5,000.00");
        IsDirty(cut).ShouldBeFalse();
        _host.Toasts.Current.ShouldNotBeNull().Title.ShouldBe("Saved");
    }

    [Fact(DisplayName = "Saving the same amount again should still send it, so a marked amount can be confirmed")]
    public async Task Edit_ShouldSendSameAmount_WhenMarked()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m, version: 3, changed: true))));
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        var (_, _, request) = _host.Saves.ShouldHaveSingleItem();
        request.Pay.Amount.ShouldBe(4_800m);
        request.Pay.ExpectedVersion.ShouldBe(3u);
    }

    [Fact(DisplayName = "Cancel should close the editor, keep the saved amount and send nothing")]
    public async Task Cancel_ShouldSendNothing()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "9999");

        // Act
        await ClickRowAsync(cut, PatName, "Cancel");

        // Assert
        cut.FindAll("input[aria-label='Amount for Kowalski, Pat']").ShouldBeEmpty();
        Row(cut, PatName).TextContent.ShouldContain("$4,800.00");
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Escape should close the editor and send nothing")]
    public async Task Escape_ShouldSendNothing()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "9999");

        // Act
        await AmountInput(cut, PatName).KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert
        cut.FindAll("input[aria-label='Amount for Kowalski, Pat']").ShouldBeEmpty();
        _host.Saves.ShouldBeEmpty();
    }

    [Theory(DisplayName = "An edit that is empty, zero, over-precise or too large should send nothing and say why")]
    [InlineData("", AmountErrorText, TestDisplayName = "Empty")]
    [InlineData("0", AmountErrorText, TestDisplayName = "Zero")]
    [InlineData("12.345", "Use whole cents, like 25.00.", TestDisplayName = "Three decimals")]
    [InlineData("10000000", "The most you can enter is $9,999,999.99.", TestDisplayName = "Above the maximum")]
    public async Task Edit_ShouldSendNothing_WhenAmountIsInvalid(string text, string expected)
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, text);

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        _host.Saves.ShouldBeEmpty();
        Row(cut, PatName).TextContent.ShouldContain(expected);
    }

    [Fact(DisplayName = "Remove should ask first, then send the row's version, reload pay and drop the row")]
    public async Task Remove_ShouldSendVersion_AfterConfirm()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Rows()), _host.Ok(PayOf(Payee(Tri, TriName, 3_150m, version: 5))));
        _host.SetupRemove(() => Task.FromResult(_host.Responses.Accepted()));
        var cut = _host.Render();

        // Act
        await ClickRowAsync(cut, PatName, "Remove");
        var asked = Text(cut);
        var sentBeforeConfirm = _host.Removes.Count;
        await ConfirmAsync(cut);

        // Assert
        asked.ShouldContain("Remove this amount?");
        sentBeforeConfirm.ShouldBe(0);
        _host.Removes.ShouldHaveSingleItem().ShouldBe((Year, Pat, 3u));
        RowNames(cut).ShouldBe([TriName]);
    }

    [Fact(DisplayName = "Cancelling the remove dialog should send nothing and keep the row")]
    public async Task Remove_ShouldSendNothing_WhenCancelled()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await CancelDialogAsync(cut);

        // Assert
        _host.Removes.ShouldBeEmpty();
        RowNames(cut).ShouldContain(PatName);
    }

    [Fact(DisplayName = "The remove dialog should warn only when a 1099-NEC was already sent")]
    public async Task Remove_ShouldWarn_OnlyWhenReturnWasSent()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await ClickRowAsync(cut, TriName, "Remove");
        var sent = Text(cut);
        await CancelDialogAsync(cut);
        await ClickRowAsync(cut, PatName, "Remove");
        var notSent = Text(cut);

        // Assert
        sent.ShouldContain("A 1099-NEC was already sent for this bowler. Removing the amount will mark it for correction.");
        notSent.ShouldNotContain("A 1099-NEC was already sent");
    }

    [Fact(DisplayName = "The remove dialog should not say there will be no 1099-NEC while one is being sent")]
    public async Task Remove_ShouldWarn_WhenReturnIsBeingSent()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m, version: 3, returnStatus: TaxReturnStatusValues.Filing))));
        var cut = _host.Render();

        // Act
        await ClickRowAsync(cut, PatName, "Remove");

        // Assert
        Text(cut).ShouldContain("A 1099-NEC is being sent for this bowler.");
        Text(cut).ShouldNotContain("will not get a 1099-NEC");
    }

    [Fact(DisplayName = "Removing an amount from a completed year should say pay is open again")]
    public async Task Remove_ShouldSayReopened_WhenYearWasComplete()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Ok(Completed(Payee(Pat, PatName, 4_800m, version: 3))),
            _host.Ok(PayOf()));
        _host.SetupRemove(() => Task.FromResult(_host.Responses.Accepted()));
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        Text(cut).ShouldContain(ReopenedText);
    }

    [Fact(DisplayName = "A failed remove should say it may or may not have gone through and keep the row")]
    public async Task Remove_ShouldShowError_WhenItFails()
    {
        // Arrange
        _host.SetupRemove(() => Task.FromResult(_host.Responses.FailedWrite(HttpStatusCode.InternalServerError)));
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(MaybeSentText, StringComparison.Ordinal));
        RowNames(cut).ShouldContain(PatName);
        _host.Removes.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 409 on an edit should reload both reads, close every editor, say so and never resend")]
    public async Task Edit_ShouldReloadEverything_WhenSaveConflicts()
    {
        // Arrange
        _host.SetupSave(() => _host.Responses.ProblemAsync<SetTaxPayAmountResponse>(
            HttpStatusCode.Conflict, "The amount changed or was removed. Reload and try again."));
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await ClickRowAsync(cut, TriName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        cut.FindAll("input[aria-label^='Amount for']").ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 409 on a remove should reload both reads, close every editor and say so")]
    public async Task Remove_ShouldReloadEverything_WhenItConflicts()
    {
        // Arrange
        _host.SetupRemove(() => _host.Responses.ProblemWriteAsync(
            HttpStatusCode.Conflict, "The amount changed or was removed. Reload and try again."));
        var cut = RenderRows();
        await ClickRowAsync(cut, TriName, "Edit");
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        cut.FindAll("input[aria-label^='Amount for']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler who has since died should show the tag and still be editable and removable")]
    public async Task Deceased_ShouldStillBeEditableAndRemovable()
    {
        // Arrange
        _host.SetupSaveOk();
        _host.SetupRemove(() => Task.FromResult(_host.Responses.Accepted()));
        var cut = RenderRows();
        var tag = Row(cut, DevonName).TextContent;

        // Act
        await ClickRowAsync(cut, DevonName, "Edit");
        await TypeAmountAsync(cut, DevonName, "2600");
        await ClickRowAsync(cut, DevonName, "Save");
        await ClickRowAsync(cut, DevonName, "Remove");
        await ConfirmAsync(cut);

        // Assert
        tag.ShouldContain("Deceased");
        _host.Saves.ShouldHaveSingleItem().Request.Pay.ExpectedVersion.ShouldBe(2u);
        _host.Removes.ShouldHaveSingleItem().Version.ShouldBe(2u);
    }
}