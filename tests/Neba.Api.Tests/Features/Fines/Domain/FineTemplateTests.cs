using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.Domain;

[UnitTest]
[Component("Fines")]
public sealed class FineTemplateTests
{
    [Fact(DisplayName = "Create should trim the name and description")]
    public void Create_ShouldTrimText_WhenPadded()
    {
        // Arrange

        // Act
        var result = FineTemplate.Create("  Late  ", "  Arrived late.  ", 5m);

        // Assert
        result.Value.Name.ShouldBe("Late");
        result.Value.Description.ShouldBe("Arrived late.");
        result.Value.IsRetired.ShouldBeFalse();
    }

    [Theory(DisplayName = "Create should refuse a blank name")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Spaces")]
    public void Create_ShouldRefuse_WhenNameIsBlank(string name)
    {
        // Arrange

        // Act
        var result = FineTemplate.Create(name, FineTemplateFactory.ValidDescription, 5m);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.NameRequired);
    }

    [Fact(DisplayName = "Create should refuse a blank description")]
    public void Create_ShouldRefuse_WhenDescriptionIsBlank()
    {
        // Arrange

        // Act
        var result = FineTemplate.Create(FineTemplateFactory.ValidName, " ", 5m);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.DescriptionRequired);
    }

    [Theory(DisplayName = "Create should refuse an amount that is not whole cents above zero and within the limit")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-1", TestDisplayName = "Negative")]
    [InlineData("1.005", TestDisplayName = "Part of a cent")]
    [InlineData("10000", TestDisplayName = "Over the limit")]
    public void Create_ShouldRefuse_WhenAmountIsInvalid(string amount)
    {
        // Arrange
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var result = FineTemplate.Create(FineTemplateFactory.ValidName, FineTemplateFactory.ValidDescription, value);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.DefaultAmountInvalid);
    }

    [Fact(DisplayName = "Create should accept the largest amount")]
    public void Create_ShouldSucceed_WhenAmountIsTheLimit()
    {
        // Arrange

        // Act
        var result = FineTemplate.Create(
            FineTemplateFactory.ValidName, FineTemplateFactory.ValidDescription, FineLimits.MaxAmount);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Update should retire a fine and bring it back")]
    public void Update_ShouldRetireAndRestore()
    {
        // Arrange
        var template = FineTemplateFactory.Create();

        // Act
        _ = template.Update(template.Name, template.Description, template.DefaultAmount, isRetired: true);
        var retired = template.IsRetired;
        _ = template.Update(template.Name, template.Description, template.DefaultAmount, isRetired: false);

        // Assert
        retired.ShouldBeTrue();
        template.IsRetired.ShouldBeFalse();
    }

    [Fact(DisplayName = "Update should leave the fine alone when it is refused")]
    public void Update_ShouldChangeNothing_WhenRefused()
    {
        // Arrange
        var template = FineTemplateFactory.Create();

        // Act
        var result = template.Update("Another", "Another.", 0m, isRetired: true);

        // Assert
        result.IsError.ShouldBeTrue();
        template.Name.ShouldBe(FineTemplateFactory.ValidName);
        template.IsRetired.ShouldBeFalse();
    }

    [Fact(DisplayName = "A fine that has been given should not be deleted")]
    public void EnsureCanDelete_ShouldRefuse_WhenGiven()
    {
        // Arrange

        // Act
        var result = FineTemplate.EnsureCanDelete(hasBeenGiven: true);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.HasBeenGiven);
    }

    [Fact(DisplayName = "A fine never given should be deletable")]
    public void EnsureCanDelete_ShouldSucceed_WhenNeverGiven()
    {
        // Arrange

        // Act
        var result = FineTemplate.EnsureCanDelete(hasBeenGiven: false);

        // Assert
        result.IsError.ShouldBeFalse();
    }
}
