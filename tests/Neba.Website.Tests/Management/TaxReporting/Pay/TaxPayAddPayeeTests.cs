using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Pay;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayAddPayeeTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<IRenderedComponent<TaxPayPage>> RenderPickedAsync(string amount = "2500")
    {
        _host.SetupSearch("Hwa", Found(Alex, AlexName));
        var cut = _host.Render();
        await _host.PickAsync(cut, "Hwa", AlexName);
        if (!string.IsNullOrEmpty(amount))
        {
            await TypeAsync(cut, AddAmountInput, amount);
        }

        return cut;
    }

    private static IEnumerable<string> OptionTexts(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll(Option).Select(option => option.TextContent);

    [Fact(DisplayName = "Add should send a new amount with no expected version, then reload pay only and say Saved")]
    public async Task Add_ShouldSendNewAmount_ThenReloadPayOnly()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))),
            _host.Ok(PayOf(Payee(Pat, PatName, 4_800m), Payee(Alex, AlexName, 2_500m, version: 7))));
        _host.SetupSaveOk();
        var cut = await RenderPickedAsync();
        var countReads = _host.CountCalls.Count;

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        var (year, bowlerId, request) = _host.Saves.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        bowlerId.ShouldBe(Alex);
        request.Year.ShouldBe(Year);
        request.BowlerId.ShouldBe(Alex);
        request.Pay.Amount.ShouldBe(2_500m);
        request.Pay.ExpectedVersion.ShouldBeNull();
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.Count.ShouldBe(countReads + 1);
        Row(cut, AlexName).TextContent.ShouldContain("$2,500.00");
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A saved add should toast Saved with no name and no amount")]
    public async Task Add_ShouldToastWithoutNameOrAmount()
    {
        // Arrange
        _host.SetupSaveOk();
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        var toast = _host.Toasts.Current.ShouldNotBeNull();
        toast.Title.ShouldBe("Saved");
        (toast.Title + toast.Message).ShouldNotContain("Hwang");
        (toast.Title + toast.Message).ShouldNotContain("2,500");
        (toast.Title + toast.Message).ShouldNotContain("2500");
    }

    [Fact(DisplayName = "An add that reopens a completed year should say pay is open again")]
    public async Task Add_ShouldSayYearReopened_WhenApiSaysSo()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Completed(Payee(Pat, PatName, 4_800m))), _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));
        _host.SetupSaveOk(yearReopened: true);
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        Text(cut).ShouldContain(ReopenedText);
    }

    [Theory(DisplayName = "An amount that is empty, zero, negative, over-precise, too large or unreadable should send nothing")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-5", TestDisplayName = "Negative")]
    [InlineData("12.345", TestDisplayName = "Three decimals")]
    [InlineData("10000000", TestDisplayName = "Above the maximum")]
    [InlineData("abc", TestDisplayName = "Letters")]
    public async Task Add_ShouldSendNothing_WhenAmountIsInvalid(string amount)
    {
        // Arrange
        var cut = await RenderPickedAsync(amount);

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        _host.Saves.ShouldBeEmpty();
        _host.PayCalls.ShouldBe([Year, LastYear]);
    }

    [Fact(DisplayName = "Add with no bowler chosen should send nothing")]
    public async Task Add_ShouldSendNothing_WhenNoBowlerIsChosen()
    {
        // Arrange
        var cut = _host.Render();
        await TypeAsync(cut, AddAmountInput, "2500");

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        _host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A chosen bowler should show as a chip with a way to choose another")]
    public async Task Pick_ShouldShowChip_ThenChooseAnotherShouldClearIt()
    {
        // Arrange
        var cut = await RenderPickedAsync(amount: "");
        var chipText = Text(cut);

        // Act
        await cut.FindAll("a, button").Single(link => link.TextContent.Trim() == "Choose another").ClickAsync(new());

        // Assert
        chipText.ShouldContain(AlexName);
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "The picker should leave out a bowler who already has an amount this year")]
    public async Task Picker_ShouldExcludePaidBowlers()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));
        _host.SetupSearch("Kow", Found(Pat, "Pat Kowalski"), Found(Alex, "Kowalski, Alex"));
        var cut = _host.Render();

        // Act
        await cut.InvokeAsync(() => cut.Find(PickerInput).TriggerEvent("onfocus", new Microsoft.AspNetCore.Components.Web.FocusEventArgs()));
        await cut.InvokeAsync(() => cut.Find(PickerInput).Input("Kow"));
        _host.Time.Advance(TimeSpan.FromMilliseconds(300));

        // Assert
        await cut.WaitForAssertionAsync(() => OptionTexts(cut).ShouldHaveSingleItem().ShouldContain("Kowalski, Alex"));
    }

    [Fact(DisplayName = "The add form should tell staff to add a missing bowler in the Software first")]
    public void Form_ShouldExplainMissingBowler()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("Not on the list? Add the bowler in the Software first.");
        Text(cut).ShouldContain("They appear here after the Software's bowler sync.");
    }

    [Fact(DisplayName = "The suggested amount button should fill the amount with rate times entries")]
    public async Task UseSuggested_ShouldFillAmount()
    {
        // Arrange
        var cut = await RenderPickedAsync(amount: "");
        await TypeAsync(cut, RateInput, "5.5");

        // Act
        await ClickAsync(cut, "Use suggested $550.00");

        // Assert
        decimal.Parse(cut.Find(AddAmountInput).GetAttribute("value")!, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBe(550m);
        _host.Saves.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A refused save should show the right words, keep the form and not reload")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "This bowler cannot be chosen.", TestDisplayName = "422 shows the API's words")]
    [InlineData(HttpStatusCode.NotFound, NotFoundText, TestDisplayName = "404 shows the executor's own text")]
    [InlineData(HttpStatusCode.Forbidden, NoPermissionText, TestDisplayName = "403 says no permission")]
    [InlineData(HttpStatusCode.InternalServerError, MaybeSentText, TestDisplayName = "500 says it may have gone through")]
    public async Task Add_ShouldShowError_WhenSaveIsRefused(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupSave(() => status is HttpStatusCode.Forbidden or HttpStatusCode.InternalServerError
            ? Task.FromResult(_host.Responses.Failed<SetTaxPayAmountResponse>(status))
            : _host.Responses.ProblemAsync<SetTaxPayAmountResponse>(status, "This bowler cannot be chosen."));
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(expected, StringComparison.Ordinal));
        Text(cut).ShouldContain(AlexName);
        cut.Find(AddAmountInput).GetAttribute("value").ShouldBe("2500");
        _host.PayCalls.ShouldBe([Year, LastYear]);
        _host.Saves.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 409 on add should reload both reads, drop the form, say so, and never resend")]
    public async Task Add_ShouldReloadEverything_WhenSaveConflicts()
    {
        // Arrange
        _host.SetupSave(() => _host.Responses.ProblemAsync<SetTaxPayAmountResponse>(
            HttpStatusCode.Conflict, "This bowler already has an amount for the year. Reload and change it."));
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, LastYear, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.Count.ShouldBe(1);
    }
}