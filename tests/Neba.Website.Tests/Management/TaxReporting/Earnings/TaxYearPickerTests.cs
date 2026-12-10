using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxYearPickerTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly List<int> _changes = [];

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TaxYearPicker> Render(IReadOnlyCollection<TaxYearResponse>? years, int selected)
        => _ctx.Render<TaxYearPicker>(parameters => parameters
            .Add(p => p.Years, years)
            .Add(p => p.Selected, selected)
            .Add(p => p.OnChange, year => _changes.Add(year)));

    private static TaxYearResponse[] ThreeYears() =>
    [
        TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
        TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
        TaxYearResponseFactory.Create(year: 2025, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
    ];

    [Fact(DisplayName = "The picker should list the years newest first and mark the current one")]
    public void Picker_ShouldMarkCurrent_WhenYearsLoad()
    {
        // Arrange
        // Act
        var cut = Render(ThreeYears(), 2026);

        // Assert
        var options = cut.FindAll("select[aria-label='Tax year'] option");
        options.Select(option => option.TextContent).ShouldBe(["2027", "2026 (current)", "2025"]);
        options.Select(option => option.GetAttribute("value")).ShouldBe(["2027", "2026", "2025"]);
        cut.Find("select").HasAttribute("disabled").ShouldBeFalse();
        cut.Find("select").GetAttribute("value").ShouldBe("2026");
    }

    [Fact(DisplayName = "A selected year the API does not list should be added in order")]
    public void Picker_ShouldAddSelectedYear_WhenNotListed()
    {
        // Arrange
        TaxYearResponse[] years =
        [
            TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2024, noThreshold: true, isCurrent: false),
        ];

        // Act
        var cut = Render(years, 2025);

        // Assert
        cut.FindAll("option").Select(option => option.TextContent).ShouldBe(["2026 (current)", "2025", "2024"]);
    }

    [Fact(DisplayName = "While the years load the picker should be disabled, holding only the selected year")]
    public void Picker_ShouldBeDisabled_WhenYearsAreNull()
    {
        // Arrange
        // Act
        var cut = Render(years: null, 2026);

        // Assert
        cut.Find("select").HasAttribute("disabled").ShouldBeTrue();
        cut.FindAll("option").Select(option => option.TextContent).ShouldBe(["2026"]);
    }

    [Fact(DisplayName = "Picking another year should raise it as a number")]
    public async Task Picker_ShouldRaiseYear_WhenAnotherIsPicked()
    {
        // Arrange
        var cut = Render(ThreeYears(), 2026);

        // Act
        await cut.Find("select").ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _changes.ShouldBe([2025]);
    }

    [Theory(DisplayName = "Picking the same year or a value that is not a year should raise nothing")]
    [InlineData("2026", TestDisplayName = "Same year")]
    [InlineData("abc", TestDisplayName = "Not a number")]
    [InlineData("-2025", TestDisplayName = "Signed")]
    public async Task Picker_ShouldRaiseNothing_WhenValueIsNotANewYear(string value)
    {
        // Arrange
        var cut = Render(ThreeYears(), 2026);

        // Act
        await cut.Find("select").ChangeAsync(new ChangeEventArgs { Value = value });

        // Assert
        _changes.ShouldBeEmpty();
    }
}
