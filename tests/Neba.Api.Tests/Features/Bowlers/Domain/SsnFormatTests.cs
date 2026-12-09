using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class SsnFormatTests
{
    [Theory(DisplayName = "TryNormalize should return the nine digits when the value has nine digits after dashes and spaces are dropped")]
    [InlineData("923456789", "923456789", TestDisplayName = "Digits only")]
    [InlineData("923-45-6789", "923456789", TestDisplayName = "Dashes")]
    [InlineData("923 45 6789", "923456789", TestDisplayName = "Spaces")]
    [InlineData(" 923-45 6789 ", "923456789", TestDisplayName = "Mixed, with padding")]
    public void TryNormalize_ShouldReturnDigits_WhenNineDigitsRemain(string raw, string expected)
    {
        // Arrange

        // Act
        var result = SsnFormat.TryNormalize(raw, out var digits);

        // Assert
        result.ShouldBeTrue();
        digits.ShouldBe(expected);
    }

    [Theory(DisplayName = "TryNormalize should fail when the value is not exactly nine ASCII digits")]
    [InlineData("92345678", TestDisplayName = "Eight digits")]
    [InlineData("9234567890", TestDisplayName = "Ten digits")]
    [InlineData("92345678A", TestDisplayName = "A letter")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("923.45.6789", TestDisplayName = "Dots")]
    [InlineData("٩٢٣٤٥٦٧٨٩", TestDisplayName = "Arabic-Indic digits")]
    public void TryNormalize_ShouldFail_WhenNotNineAsciiDigits(string raw)
    {
        // Arrange

        // Act
        var result = SsnFormat.TryNormalize(raw, out var digits);

        // Assert
        result.ShouldBeFalse();
        digits.ShouldBeNull();
    }

#nullable disable
    [Fact(DisplayName = "TryNormalize should fail when the value is null")]
    public void TryNormalize_ShouldFail_WhenNull()
    {
        // Arrange

        // Act
        var result = SsnFormat.TryNormalize(null, out var digits);

        // Assert
        result.ShouldBeFalse();
        digits.ShouldBeNull();
    }
#nullable enable
}
