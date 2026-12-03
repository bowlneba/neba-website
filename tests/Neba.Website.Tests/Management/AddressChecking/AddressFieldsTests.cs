using Bunit;

using Microsoft.AspNetCore.Components.Forms;

using Neba.Api.Contacts.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Tests.Management.AddressChecking;

[UnitTest]
[Component("Website.Management.AddressChecking")]
public sealed class AddressFieldsTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private int _unitChanges;
    private int _lookupFieldChanges;

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Every field but the unit should be labelled as required")]
    public void Render_ShouldMarkRequiredFields_WhenShown()
    {
        // Arrange
        // Act
        var cut = Render(AddressFormModelFactory.Create());

        // Assert
        var labels = cut.FindAll("label").ToDictionary(
            label => label.GetAttribute("for")!,
            label => label.TextContent.Contains("(required)", StringComparison.Ordinal));
        labels.Where(label => label.Value).Select(label => label.Key)
            .ShouldBe(["a-street", "a-city", "a-country", "a-region", "a-postal-code"]);
        labels["a-unit"].ShouldBeFalse();
    }

    [Theory(DisplayName = "The country field should decide whether the labels name provinces and postal codes")]
    [InlineData(true, "State or province", "ZIP or postal code", TestDisplayName = "With a country")]
    [InlineData(false, "State", "ZIP", TestDisplayName = "Without a country")]
    public void Render_ShouldLabelByCountryField_WhenShownOrHidden(bool showCountry, string region, string postalCode)
    {
        // Arrange
        // Act
        var cut = Render(AddressFormModelFactory.Create(), showCountry);

        // Assert
        cut.FindAll("#a-country").Count.ShouldBe(showCountry ? 1 : 0);
        cut.Find("label[for=a-region]").TextContent.Replace("(required)", string.Empty, StringComparison.Ordinal).Trim().ShouldBe(region);
        cut.Find("label[for=a-postal-code]").TextContent.Replace("(required)", string.Empty, StringComparison.Ordinal).Trim().ShouldBe(postalCode);
    }

    [Fact(DisplayName = "Regions should be listed by name, with the code as the value")]
    public void Render_ShouldSortRegionsByName_WhenLoaded()
    {
        // Arrange
        // Act
        var cut = Render(AddressFormModelFactory.Create());

        // Assert
        var options = cut.FindAll("#a-region option").Skip(1).ToList();
        var expected = RegionOptionFactory.CreateUsStates().OrderBy(state => state.Name, StringComparer.Ordinal).ToList();
        options.Select(option => option.TextContent).ShouldBe(expected.Select(state => state.Name));
        options.Select(option => option.GetAttribute("value")).ShouldBe(expected.Select(state => state.Code));
    }

    [Fact(DisplayName = "The current region should stay as an option while its list is loading")]
    public void Render_ShouldKeepCurrentRegion_WhenListIsNotLoaded()
    {
        // Arrange
        var model = AddressFormModelFactory.Create(country: Country.Canada, region: "ON");

        // Act
        var cut = Render(model, provinces: false);

        // Assert
        cut.FindAll("#a-region option").Select(option => option.GetAttribute("value")).ShouldBe([string.Empty, "ON"]);
    }

    [Fact(DisplayName = "Changing the country should clear the region, swap the list and report a lookup field")]
    public void ChangeCountry_ShouldSwapRegionsAndClearRegion_WhenPicked()
    {
        // Arrange
        var model = AddressFormModelFactory.Create();
        var cut = Render(model);

        // Act
        cut.Find("#a-country").Change(AddressFormModel.Canada);

        // Assert
        model.Region.ShouldBeEmpty();
        cut.FindAll("#a-region option").Count.ShouldBe(RegionOptionFactory.CreateCanadianProvinces().Count + 1);
        _lookupFieldChanges.ShouldBe(1);
        _unitChanges.ShouldBe(0);
    }

    [Theory(DisplayName = "A change should bind the field and say whether it was the unit")]
    [InlineData("a-street", 0, 1, TestDisplayName = "Street")]
    [InlineData("a-city", 0, 1, TestDisplayName = "City")]
    [InlineData("a-postal-code", 0, 1, TestDisplayName = "Postal code")]
    [InlineData("a-unit", 1, 0, TestDisplayName = "Unit")]
    public void Change_ShouldBindAndReport_WhenFieldChanges(string id, int unitChanges, int lookupFieldChanges)
    {
        // Arrange
        var model = AddressFormModelFactory.Create();
        var cut = Render(model);

        // Act
        cut.Find("#" + id).Change("changed");

        // Assert
        new[] { model.Street, model.City, model.PostalCode, model.Unit }.ShouldContain("changed");
        _unitChanges.ShouldBe(unitChanges);
        _lookupFieldChanges.ShouldBe(lookupFieldChanges);
    }

    [Fact(DisplayName = "The unit warning should be tied to the unit field")]
    public void Render_ShouldDescribeUnitWithWarning_WhenGiven()
    {
        // Arrange
        var model = AddressFormModelFactory.Create();

        // Act
        var cut = _ctx.Render<AddressFields>(parameters => parameters
            .AddCascadingValue(new EditContext(model))
            .Add(p => p.Model, model)
            .Add(p => p.IdPrefix, "a")
            .Add(p => p.UsStates, RegionOptionFactory.CreateUsStates())
            .Add(p => p.UnitWarning, "Check the unit."));

        // Assert
        cut.Find("#a-unit").GetAttribute("aria-describedby").ShouldBe("a-unit-warning");
        cut.Find("#a-unit-warning").TextContent.ShouldBe("Check the unit.");
    }

    private IRenderedComponent<AddressFields> Render(AddressFormModel model, bool showCountry = true, bool provinces = true)
        => _ctx.Render<AddressFields>(parameters => parameters
            .AddCascadingValue(new EditContext(model))
            .Add(p => p.Model, model)
            .Add(p => p.IdPrefix, "a")
            .Add(p => p.ShowCountry, showCountry)
            .Add(p => p.UsStates, RegionOptionFactory.CreateUsStates())
            .Add(p => p.CanadianProvinces, provinces ? RegionOptionFactory.CreateCanadianProvinces() : null)
            .Add(p => p.OnUnitChanged, () => _unitChanges++)
            .Add(p => p.OnLookupFieldChanged, () => _lookupFieldChanges++));
}
