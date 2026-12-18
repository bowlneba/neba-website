using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Pay;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayRecoveryTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A reload that no longer has an edited row should drop its editor and leave the page clean")]
    public async Task Reload_ShouldDropEditor_WhenRowIsGone()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Ok(PayOf(Payee(Pat, PatName, 4_800m), Payee(Tri, TriName, 3_150m))),
            _host.Ok(PayOf(Payee(Pat, PatName, 5_000m))));
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, TriName, "Edit");
        await TypeAmountAsync(cut, TriName, "9999");
        await ClickRowAsync(cut, PatName, "Edit");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        cut.FindAll("input[aria-label^='Amount for']").ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
        IsBlocked(PageButton(cut, CompleteButton)).ShouldBeFalse();
    }

    [Fact(DisplayName = "After a save that may not have gone through, Reload should read pay and the count again")]
    public async Task Reload_ShouldReadAgain_AfterFailedSave()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));
        _host.SetupSave(() => Task.FromResult(_host.Responses.Failed<Neba.Api.Contracts.TaxReporting.SetTaxPayAmount.SetTaxPayAmountResponse>(HttpStatusCode.InternalServerError)));
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");
        await ClickRowAsync(cut, PatName, "Save");

        // Act
        await ClickAsync(cut, "Reload");

        // Assert
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        Alerts(cut).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Row buttons should stay disabled until the reload after a save answers")]
    public async Task Save_ShouldStayBusy_UntilReloadAnswers()
    {
        // Arrange
        var first = _host.Ok(PayOf(Payee(Pat, PatName, 4_800m), Payee(Tri, TriName, 3_150m)));
        var second = new TaskCompletionSource<IApiResponse<TaxPayResponse>>();
        var reads = 0;
        _host.SetupPay(Year, () => reads++ == 0 ? Task.FromResult(first) : second.Task);
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");

        // Act
        var saving = ClickRowAsync(cut, PatName, "Save");
        var disabledWhileReading = Row(cut, TriName).QuerySelectorAll("button").All(button => button.HasAttribute("disabled"));
        second.SetResult(first);
        await saving;

        // Assert
        disabledWhileReading.ShouldBeTrue();
        await cut.WaitForAssertionAsync(() => Row(cut, TriName).QuerySelectorAll("button")
            .ShouldAllBe(button => !button.HasAttribute("disabled")));
    }

    [Fact(DisplayName = "A failed reload should say the list may be old and offer Reload")]
    public async Task Reload_ShouldSayListMayBeOld_WhenItFails()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))),
            _host.Responses.Failed<TaxPayResponse>(HttpStatusCode.InternalServerError));
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains("The list could not be reloaded and may be old.", StringComparison.Ordinal));
        RowNames(cut).ShouldBe([PatName]);
        cut.FindAll("button").ShouldContain(button => button.TextContent.Trim() == "Reload");
    }

    [Fact(DisplayName = "A marked amount and a filed amount that differs should say so, with a link to the NEC filing")]
    public void Row_ShouldShowCountAndCorrectionMarks()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(
            Pat, PatName, 4_800m, changed: true, returnStatus: TaxReturnStatusValues.Filed, needsCorrection: true))));

        // Act
        var cut = _host.Render();

        // Assert
        var row = Row(cut, PatName);
        row.TextContent.ShouldContain("Count changed");
        row.TextContent.ShouldContain("Filed amount differs.");
        row.QuerySelector("a[href='/management/tax/filing?year=2026&form=1099-nec']").ShouldNotBeNull();
    }

    [Fact(DisplayName = "The page should be titled and label the bowler field only while it has an input")]
    public async Task Page_ShouldTitleAndLabelBowler()
    {
        // Arrange
        _host.SetupSearch("Ale", Found(Alex, AlexName));
        var cut = _host.Render();
        var labelled = cut.FindAll("label[for='pay-bowler']").Count;

        // Act
        await _host.PickAsync(cut, "Ale", AlexName);

        // Assert
        labelled.ShouldBe(1);
        cut.FindAll("label[for='pay-bowler']").ShouldBeEmpty();
        _host.Ctx.Render(cut.FindComponent<PageTitle>().Instance.ChildContent!).Markup.ShouldBe("Pay - BowlNEBA");
    }
}