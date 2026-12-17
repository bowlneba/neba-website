using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.TaxBandits;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxBanditsNameTests
{
    [Theory(DisplayName = "A name should be written in the characters TaxBandits takes")]
    [InlineData("Sean", "O'Brien", "Sean OBrien", TestDisplayName = "Apostrophe dropped")]
    [InlineData("J.", "St. John", "J St John", TestDisplayName = "Periods dropped")]
    [InlineData("José", "Peña", "Jose Pena", TestDisplayName = "Accents stripped")]
    [InlineData("Søren", "Łukasz", "Soren Lukasz", TestDisplayName = "Special letters mapped")]
    [InlineData("Mary-Kate", "B&B", "Mary-Kate B&B", TestDisplayName = "Hyphen and ampersand kept")]
    [InlineData(" Testy ", "Van   Sample", "Testy Van Sample", TestDisplayName = "Extra spaces removed")]
    public void TryFormat_ShouldFormat(string first, string last, string expected)
    {
        // Arrange
        var name = NameFactory.Create(first, last);

        // Act
        var formatted = TaxBanditsName.TryFormat(name, out var result);

        // Assert
        formatted.ShouldBeTrue();
        result.ShouldBe(expected);
    }

    [Theory(DisplayName = "A name should be refused rather than cut short or changed")]
    [InlineData(19, 20, true, TestDisplayName = "Exactly forty")]
    [InlineData(20, 20, false, TestDisplayName = "Forty-one")]
    public void TryFormat_ShouldLimitLength(int firstLength, int lastLength, bool expected)
    {
        // Arrange
        var name = NameFactory.Create(new string('a', firstLength), new string('b', lastLength));

        // Act
        var formatted = TaxBanditsName.TryFormat(name, out _);

        // Assert
        formatted.ShouldBe(expected);
    }

    [Theory(DisplayName = "A character TaxBandits does not take should refuse the name")]
    [InlineData("R2", TestDisplayName = "Digit")]
    [InlineData("李", TestDisplayName = "Non-Latin letter")]
    [InlineData("'", TestDisplayName = "Nothing left")]
    public void TryFormat_ShouldRefuse_WhenCharacterNotTaken(string first)
    {
        // Arrange
        var name = NameFactory.Create(first, "Sample");

        // Act
        var formatted = TaxBanditsName.TryFormat(name, out var result);

        // Assert
        formatted.ShouldBeFalse();
        result.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The parts of a name should be written apart, however long")]
    public void TryFormatParts_ShouldSplit()
    {
        // Arrange
        var name = NameFactory.Create("José", new string('b', 45));

        // Act
        var formatted = TaxBanditsName.TryFormatParts(name, out var first, out var last);

        // Assert
        formatted.ShouldBeTrue();
        first.ShouldBe("Jose");
        last.ShouldBe(new string('b', 45));
    }

    [Theory(DisplayName = "A name TaxBandits cannot take should be refused, never cut")]
    [InlineData("R2", "Sample", TestDisplayName = "Digit in first")]
    [InlineData("Testy", "Sample3", TestDisplayName = "Digit in last")]
    [InlineData("...", "Sample", TestDisplayName = "Nothing left")]
    public void TryFormatParts_ShouldRefuse(string firstName, string lastName)
    {
        // Arrange
        var name = NameFactory.Create(firstName, lastName);

        // Act
        var formatted = TaxBanditsName.TryFormatParts(name, out _, out _);

        // Assert
        formatted.ShouldBeFalse();
    }
}