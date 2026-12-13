using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TinNameComparerTests
{
    [Fact(DisplayName = "Case, outer spaces and composed accents should not differ")]
    public void Compare_ShouldIgnoreCaseSpacesAndComposition()
    {
        // Arrange
        var owned = NameFactory.Create("René", "McDonald");

        // Act
        var differs = TinNameComparer.Compare(owned, " RENÉ ", null, "mcdonald", null);

        // Assert
        differs.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A full middle name should match its initial and nothing else")]
    [InlineData("Michael", "M", false, TestDisplayName = "Initial in the software")]
    [InlineData("M", "Michael", false, TestDisplayName = "Initial on the website")]
    [InlineData("M.", "m", false, TestDisplayName = "Trailing period")]
    [InlineData("Michael", "M.", false, TestDisplayName = "Initial with period")]
    [InlineData("Michael", "J", true, TestDisplayName = "Another initial")]
    [InlineData("Michael", "Mitchell", true, TestDisplayName = "Another name")]
    [InlineData(null, "M", true, TestDisplayName = "Only in the software")]
    [InlineData("Michael", "", false, TestDisplayName = "Blank in the software")]
    public void Compare_ShouldMatchMiddleInitial(string? ours, string theirs, bool differsExpected)
    {
        // Arrange
        var owned = NameFactory.Create(middleName: ours);

        // Act
        var differs = TinNameComparer.Compare(owned, owned.FirstName, theirs, owned.LastName, null);

        // Assert
        differs.Contains(OwnedField.MiddleName).ShouldBe(differsExpected);
    }

    [Theory(DisplayName = "A suffix should differ only when the software has one")]
    [InlineData("Jr", false, TestDisplayName = "Same without period")]
    [InlineData("Sr.", true, TestDisplayName = "Another suffix")]
    [InlineData("", false, TestDisplayName = "Blank in the software")]
    public void Compare_ShouldCompareSuffix(string theirs, bool differsExpected)
    {
        // Arrange
        var owned = NameFactory.Create(suffix: NameSuffix.Jr);

        // Act
        var differs = TinNameComparer.Compare(owned, owned.FirstName, null, owned.LastName, theirs);

        // Assert
        differs.Contains(OwnedField.Suffix).ShouldBe(differsExpected);
    }

    [Fact(DisplayName = "A blank first or last name should differ, one row per field")]
    public void Compare_ShouldReportBlankFirstAndLastName()
    {
        // Arrange
        var owned = NameFactory.Create();

        // Act
        var differs = TinNameComparer.Compare(owned, " ", null, null, null);

        // Assert
        differs.ShouldBe([OwnedField.FirstName, OwnedField.LastName]);
    }
}
