using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.TwoFactor;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayPermissionTests : IDisposable
{
    private readonly List<TaxPayHost> _hosts = [];

    public void Dispose() => _hosts.ForEach(host => host.Dispose());

    private TaxPayHost Host(bool canEnter)
    {
        var host = new TaxPayHost(canEnter);
        _hosts.Add(host);
        host.SetupPay(Year, host.Ok(PayOf(Payee(Pat, PatName, 4_800m), Payee(Tri, TriName, 3_150m, returnStatus: TaxReturnStatusValues.Filed))));
        return host;
    }

    [Fact(DisplayName = "A viewer should see the amounts, the entry count and the status")]
    public void Viewer_ShouldSeeData()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        RowNames(cut).ShouldBe([PatName, TriName]);
        Row(cut, PatName).TextContent.ShouldContain("$4,800.00");
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("100");
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "A viewer should get no add form, no rate box, no edit or remove, no starting list and no Mark complete")]
    public void Viewer_ShouldGetNoWriteControls()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        var buttons = cut.FindAll("button").Select(button => button.TextContent.Trim()).ToList();
        buttons.ShouldNotContain("Edit");
        buttons.ShouldNotContain("Remove");
        buttons.ShouldNotContain(AddButton);
        buttons.ShouldNotContain(CompleteButton);
        buttons.ShouldNotContain(StartButton);
        cut.FindAll(PickerInput).ShouldBeEmpty();
        cut.FindAll(AddAmountInput).ShouldBeEmpty();
        cut.FindAll(RateInput).ShouldBeEmpty();
        Text(cut).ShouldNotContain("Pay per entry");
        Text(cut).ShouldNotContain("Add a person");
        host.Bowlers.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A viewer should never make a write call, and never be dirty")]
    public void Viewer_ShouldMakeNoWriteCall()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        host.Saves.ShouldBeEmpty();
        host.Removes.ShouldBeEmpty();
        host.Completions.ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Someone who may enter pay should get every write control")]
    public void Enterer_ShouldGetWriteControls()
    {
        // Arrange
        var host = Host(canEnter: true);

        // Act
        var cut = host.Render();

        // Assert
        var buttons = cut.FindAll("button").Select(button => button.TextContent.Trim()).ToList();
        buttons.ShouldContain("Edit");
        buttons.ShouldContain("Remove");
        buttons.ShouldContain(AddButton);
        buttons.ShouldContain(CompleteButton);
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        cut.FindAll(RateInput).ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Pay should never ask for a two-factor code, even after a plain refusal")]
    public async Task Pay_ShouldNeverAskForCode()
    {
        // Arrange
        var host = Host(canEnter: true);
        host.SetupRemove(() => Task.FromResult(host.Responses.FailedWrite(System.Net.HttpStatusCode.Forbidden)));
        var cut = host.Render();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.FindComponents<RecentCodeGate>().ShouldBeEmpty();
        Alerts(cut).ShouldContain(text => text.Contains(NoPermissionText, StringComparison.Ordinal));
    }
}
