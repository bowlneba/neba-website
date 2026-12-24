using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines;

[UnitTest]
[Component("Fines")]
public sealed class FineTemplateInputValidatorTests
{
    private readonly FineTemplateInputValidator _validator = new();

    [Fact(DisplayName = "Validate should accept a complete input")]
    public void Validate_ShouldSucceed_WhenInputIsValid()
    {
        // Arrange
        var input = FineTemplateInputFactory.Create(defaultAmount: FineLimits.MaxAmount);

        // Act
        var result = _validator.Validate(input);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a missing or oversized text")]
    [InlineData(0, 10, "FineTemplateInput.NameRequired", TestDisplayName = "No name")]
    [InlineData(64, 10, "FineTemplateInput.NameTooLong", TestDisplayName = "Long name")]
    [InlineData(10, 0, "FineTemplateInput.DescriptionRequired", TestDisplayName = "No description")]
    [InlineData(10, 501, "FineTemplateInput.DescriptionTooLong", TestDisplayName = "Long description")]
    public void Validate_ShouldRefuseText(int nameLength, int descriptionLength, string code)
    {
        // Arrange
        var input = FineTemplateInputFactory.Create(
            name: new string('a', nameLength), description: new string('a', descriptionLength));

        // Act
        var result = _validator.Validate(input);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == code);
    }

    [Theory(DisplayName = "Validate should refuse an amount out of range or with part of a cent")]
    [InlineData("0", "FineTemplateInput.DefaultAmountNotPositive", TestDisplayName = "Zero")]
    [InlineData("10000", "FineTemplateInput.DefaultAmountTooLarge", TestDisplayName = "Too large")]
    [InlineData("1.001", "FineTemplateInput.DefaultAmountNotWholeCents", TestDisplayName = "Part of a cent")]
    public void Validate_ShouldRefuseAmount(string amount, string code)
    {
        // Arrange
        var input = FineTemplateInputFactory.Create(
            defaultAmount: decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));

        // Act
        var result = _validator.Validate(input);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == code);
    }
}
