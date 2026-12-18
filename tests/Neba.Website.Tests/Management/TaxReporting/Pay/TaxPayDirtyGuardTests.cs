using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Pay;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

/// <summary>
/// The page owns dirty tracking and hands it to DirtyFormGuard. A link click, browser Back and a refresh are proved
/// only in Playwright (TaxPay.spec.ts): the router is static, so bUnit cannot show a real navigation.
/// </summary>
[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayDirtyGuardTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    private IRenderedComponent<TaxPayPage> RenderRows()
    {
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m, version: 3), Payee(Tri, TriName, 3_150m, version: 5))));
        _host.SetupSearch("Hwa", Found(Alex, AlexName));
        return _host.Render();
    }

    [Fact(DisplayName = "A page that has just loaded should not be dirty")]
    public void Load_ShouldBeClean()
    {
        // Arrange
        // Act
        var cut = RenderRows();

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Choosing a bowler should make the page dirty, and choosing another with nothing typed should clean it")]
    public async Task Add_ShouldBeDirty_WhenBowlerIsChosen()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await _host.PickAsync(cut, "Hwa", AlexName);
        var dirtyWithBowler = IsDirty(cut);
        await cut.FindAll("a, button").Single(link => link.TextContent.Trim() == "Choose another").ClickAsync(new());

        // Assert
        dirtyWithBowler.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Typing in the add amount should make the page dirty, and emptying it should clean it")]
    public async Task Add_ShouldBeDirty_WhenAmountIsTyped()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await TypeAsync(cut, AddAmountInput, "1200");
        var dirtyWithText = IsDirty(cut);
        await TypeAsync(cut, AddAmountInput, "");

        // Assert
        dirtyWithText.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "An open editor should be clean until its text differs from the saved amount, and clean again when it matches")]
    public async Task Edit_ShouldBeDirty_OnlyWhileTextDiffers()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await ClickRowAsync(cut, PatName, "Edit");
        var cleanOnOpen = IsDirty(cut);
        await TypeAmountAsync(cut, PatName, "5000");
        var dirtyAfterTyping = IsDirty(cut);
        await TypeAmountAsync(cut, PatName, "4800");

        // Assert
        cleanOnOpen.ShouldBeFalse();
        dirtyAfterTyping.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Cancelling an edit should leave the page clean")]
    public async Task Edit_ShouldBeClean_AfterCancel()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");

        // Act
        await ClickRowAsync(cut, PatName, "Cancel");

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A saved edit should leave the page clean before anything else happens")]
    public async Task Edit_ShouldBeClean_AfterSave()
    {
        // Arrange
        _host.SetupSaveOk();
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Typed text in a starter row should make the page dirty, and skipping the row should clean it")]
    public async Task Starter_ShouldBeDirty_WhenTextIsTyped()
    {
        // Arrange
        _host.SetupPay(TaxPayHost.LastYear, _host.Ok(PayFor(LastYear, Payee(Pat, PatName, 4_000m))));
        var cut = _host.Render();
        await ClickAsync(cut, StartButton);
        var cleanWithBlankRow = IsDirty(cut);

        // Act
        await TypeAmountAsync(cut, PatName, "4500");
        var dirtyWithText = IsDirty(cut);
        await ClickRowAsync(cut, PatName, "Skip");

        // Assert
        cleanWithBlankRow.ShouldBeFalse();
        dirtyWithText.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "The rate box should never make the page dirty")]
    public async Task Rate_ShouldNeverBeDirty()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await TypeAsync(cut, RateInput, "5.50");

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A save that was added successfully should be clean before navigation")]
    public async Task Add_ShouldBeClean_AfterSave()
    {
        // Arrange
        _host.SetupSaveOk();
        var cut = RenderRows();
        await _host.PickAsync(cut, "Hwa", AlexName);
        await TypeAsync(cut, AddAmountInput, "2500");

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }
}
