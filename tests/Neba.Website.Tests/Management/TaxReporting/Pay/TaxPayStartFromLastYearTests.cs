using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Pay;
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayStartFromLastYearTests : IDisposable
{
    private readonly List<TaxPayHost> _hosts = [];

    public void Dispose() => _hosts.ForEach(host => host.Dispose());

    private TaxPayHost Host(bool canEnter = true)
    {
        var host = new TaxPayHost(canEnter);
        _hosts.Add(host);
        return host;
    }

    // Last year: Pat 4,000 (version 9) with a filed return, Tri 3,000, and Devon who has died.
    private static void SetupLastYear(TaxPayHost host)
        => host.SetupPay(
            LastYear,
            host.Ok(PayFor(
                LastYear,
                Payee(Pat, PatName, 4_000m, version: 9, returnStatus: TaxReturnStatusValues.Filed),
                Payee(Tri, TriName, 3_000m, version: 4),
                Payee(Devon, DevonName, 2_000m, version: 2, deceased: true))));

    [Fact(DisplayName = "An empty year should offer to start from last year, and read last year once")]
    public void Offer_ShouldShow_WhenYearIsEmptyAndPersonMayEnter()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);

        // Act
        var cut = host.Render();

        // Assert
        PageButton(cut, StartButton).ShouldNotBeNull();
        host.PayCalls.ShouldBe([Year, LastYear]);
    }

    [Fact(DisplayName = "A viewer should not be offered a starting list")]
    public void Offer_ShouldBeHidden_ForViewer()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
    }

    [Fact(DisplayName = "A year that already has amounts should not offer a starting list")]
    public void Offer_ShouldBeHidden_WhenYearHasAmounts()
    {
        // Arrange
        var host = Host();
        host.SetupPay(Year, host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
    }

    [Fact(DisplayName = "The first tax year has no last year, so it should offer nothing and read nothing")]
    public void Offer_ShouldBeHidden_WhenLastYearIsBeforeTheFirstTaxYear()
    {
        // Arrange
        var host = Host();

        // Act
        var cut = host.Render("?year=2000");

        // Assert
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
        host.PayCalls.ShouldBe([2000]);
    }

    [Fact(DisplayName = "Starting should read last year, keep only bowlers who can be chosen, and show blank rows that send nothing")]
    public async Task Start_ShouldBuildBlankRows_WithoutSending()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        var cut = host.Render();

        // Act
        await ClickAsync(cut, StartButton);

        // Assert
        host.PayCalls.ShouldBe([Year, LastYear]);
        RowNames(cut).ShouldBe([PatName, TriName]);
        Row(cut, PatName).TextContent.ShouldContain(NotSavedYet);
        Row(cut, TriName).TextContent.ShouldContain(NotSavedYet);
        AmountValue(cut, PatName).ShouldBeEmpty();
        Text(cut).ShouldNotContain(DevonName);
        Text(cut).ShouldNotContain("$4,000.00");
        host.Saves.ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Saving a starter row should send an add with no version, even though last year's row had one")]
    public async Task Save_ShouldSendAdd_WithNoVersion()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        host.SetupPay(Year, host.Ok(PayOf()), host.Ok(PayOf(Payee(Pat, PatName, 4_500m, version: 1))));
        host.SetupSaveOk();
        var cut = host.Render();
        await ClickAsync(cut, StartButton);
        await TypeAmountAsync(cut, PatName, "4500");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        var (year, bowlerId, request) = host.Saves.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        bowlerId.ShouldBe(Pat);
        request.Pay.Amount.ShouldBe(4_500m);
        request.Pay.ExpectedVersion.ShouldBeNull();
        Row(cut, PatName).TextContent.ShouldNotContain(NotSavedYet);
        Row(cut, TriName).TextContent.ShouldContain(NotSavedYet);
    }

    [Fact(DisplayName = "A starter row with no amount above zero should send nothing")]
    public async Task Save_ShouldSendNothing_WhenAmountIsNotAboveZero()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        var cut = host.Render();
        await ClickAsync(cut, StartButton);
        await TypeAmountAsync(cut, PatName, "0");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        host.Saves.ShouldBeEmpty();
        Row(cut, PatName).TextContent.ShouldContain(NotSavedYet);
    }

    [Fact(DisplayName = "Skip should drop a starter row and send nothing")]
    public async Task Skip_ShouldDropRow()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        var cut = host.Render();
        await ClickAsync(cut, StartButton);

        // Act
        await ClickRowAsync(cut, PatName, "Skip");

        // Assert
        RowNames(cut).ShouldBe([TriName]);
        host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A last year with nobody paid should say so, and never block the page")]
    public void Offer_ShouldSayNobody_WhenLastYearIsEmpty()
    {
        // Arrange
        var host = Host();

        // Act
        var cut = host.Render();

        // Assert
        Text(cut).ShouldContain("Nobody was paid in 2025.");
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
        Alerts(cut).ShouldBeEmpty();
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A last year that fails to load should say so inline, and never block the page")]
    public void Offer_ShouldSayItFailed_WhenLastYearFails()
    {
        // Arrange
        var host = Host();
        host.SetupPay(LastYear, host.Responses.Failed<Neba.Api.Contracts.TaxReporting.GetTaxPay.TaxPayResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = host.Render();

        // Assert
        Text(cut).ShouldContain("Last year's list could not be loaded.");
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        Text(cut).ShouldContain("Nobody has pay entered for 2026.");
    }
}
