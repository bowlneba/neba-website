using Bunit;

using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayRateHelperTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Typing a rate should show rate times entries as the suggested total")]
    public async Task Rate_ShouldShowSuggestion()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await TypeAsync(cut, RateInput, "5.5");

        // Assert
        cut.Find(".pr-out").TextContent.Trim().ShouldBe("Suggested total: 5.5 x 100 entries = $550.00");
    }

    [Fact(DisplayName = "With no rate the box should say the total is not saved")]
    public void Rate_ShouldExplainItself_WhenEmpty()
    {
        // Arrange

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find(".pr-out").TextContent.Trim().ShouldBe("Type a rate to see a suggested total. It is not saved.");
    }

    [Theory(DisplayName = "A rate of zero, below zero or letters should show no suggestion")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-3", TestDisplayName = "Below zero")]
    [InlineData("abc", TestDisplayName = "Letters")]
    public async Task Rate_ShouldShowNoSuggestion_WhenNotAboveZero(string rate)
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await TypeAsync(cut, RateInput, rate);

        // Assert
        cut.Find(".pr-out").TextContent.ShouldNotContain("Suggested total:");
    }

    [Fact(DisplayName = "The box should be hidden when the total is zero")]
    public void Box_ShouldBeHidden_WhenThereAreNoEntries()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(Count()));

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(RateInput).ShouldBeEmpty();
    }

    [Fact(DisplayName = "The box should be hidden from a viewer")]
    public void Box_ShouldBeHidden_FromViewer()
    {
        // Arrange
        using var host = new TaxPayHost(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll(RateInput).ShouldBeEmpty();
        CountTable(cut).ShouldNotBeNull();
    }

    [Fact(DisplayName = "Typing a rate should send no request")]
    public async Task Rate_ShouldSendNothing()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await TypeAsync(cut, RateInput, "5.5");

        // Assert
        _host.PayCalls.ShouldBe([Year, LastYear]);
        _host.CountCalls.ShouldBe([Year]);
        _host.Saves.ShouldBeEmpty();
    }
}
