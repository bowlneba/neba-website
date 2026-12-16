using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class RecipientNameTests
{
    private const string Twenty = "Abcdefghijklmnopqrst";

    [Theory(DisplayName = "A name part over 20 characters should be refused, never cut")]
    [InlineData(Twenty, "Doe", TestDisplayName = "First name of 20")]
    [InlineData("John", Twenty, TestDisplayName = "Last name of 20")]
    public void Create_ShouldKeepAPartAtTheLimit(string firstName, string lastName)
    {
        // Arrange

        // Act
        var result = RecipientName.Create(firstName, lastName, suffix: null);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.FirstName.ShouldBe(firstName);
        result.Value.LastName.ShouldBe(lastName);
    }

    [Theory(DisplayName = "A name part one over the limit should be refused")]
    [InlineData(Twenty + "u", "Doe", TestDisplayName = "First name of 21")]
    [InlineData("John", Twenty + "u", TestDisplayName = "Last name of 21")]
    public void Create_ShouldRefuseAPartOverTheLimit(string firstName, string lastName)
    {
        // Arrange

        // Act
        var result = RecipientName.Create(firstName, lastName, suffix: null);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.NameTooLong);
    }

    [Theory(DisplayName = "A blank first or last name should be refused")]
    [InlineData(" ", "Doe", TestDisplayName = "First name")]
    [InlineData("John", "", TestDisplayName = "Last name")]
    public void Create_ShouldRefuseABlankPart(string firstName, string lastName)
    {
        // Arrange

        // Act
        var result = RecipientName.Create(firstName, lastName, suffix: null);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.NameRequired);
    }

    [Fact(DisplayName = "A suffix should be kept as its value")]
    public void Create_ShouldKeepTheSuffix()
    {
        // Arrange

        // Act
        var name = RecipientNameFactory.Create(suffix: NameSuffix.Jr);

        // Assert
        name.Suffix.ShouldBe(NameSuffix.Jr.Value);
    }

    [Fact(DisplayName = "A name should never print itself")]
    public void ToString_ShouldRedact()
    {
        // Arrange
        var name = RecipientNameFactory.Create();

        // Act
        var text = name.ToString();

        // Assert
        text.ShouldBe("[REDACTED]");
    }

    [Fact(DisplayName = "A format should hold either a name or the problem")]
    public void Format_ShouldHoldANameOrAProblem()
    {
        // Arrange
        var name = RecipientNameFactory.Create();

        // Act
        var formatted = RecipientNameFormat.Formatted(name);

        // Assert
        formatted.Name.ShouldBe(name);
        formatted.Problem.ShouldBeNull();
        RecipientNameFormat.TooLong.Problem.ShouldBe(FilingBlockReason.NameTooLong);
        RecipientNameFormat.NotSendable.Problem.ShouldBe(FilingBlockReason.NameNotSendable);
        formatted.ToString().ShouldBe("[REDACTED]");
    }
}
