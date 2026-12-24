using Neba.TestFactory.Attributes;
using Neba.Website.Server.Fines;

namespace Neba.Website.Tests.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class FineDisplayTests
{
    [Fact(DisplayName = "Money should always show cents, and an amount field should start without a sign")]
    public void Money_ShouldShowCents()
    {
        // Arrange

        // Act
        var money = FineDisplay.Money(1234.5m);
        var field = FineDisplay.AmountText(10m);

        // Assert
        money.ShouldBe("$1,234.50");
        field.ShouldBe("10.00");
    }

    [Theory(DisplayName = "Count should say fine or fines")]
    [InlineData(1, "1 fine", TestDisplayName = "one")]
    [InlineData(4, "4 fines", TestDisplayName = "several")]
    public void Count_ShouldUseTheRightWord(int count, string expected)
    {
        // Arrange

        // Act
        var text = FineDisplay.Count(count);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "Date should name the month")]
    public void Date_ShouldNameTheMonth()
    {
        // Arrange

        // Act
        var text = FineDisplay.Date(new DateOnly(2027, 1, 16));

        // Assert
        text.ShouldBe("January 16, 2027");
    }

    [Theory(DisplayName = "An amount above zero, in whole cents, up to the limit should be read")]
    [InlineData("10", TestDisplayName = "whole dollars")]
    [InlineData(" 9999.99 ", TestDisplayName = "the limit, with spaces")]
    public void TryParseAmount_ShouldAccept(string text)
    {
        // Arrange

        // Act
        var accepted = FineDisplay.TryParseAmount(text, out var amount, out var problem);

        // Assert
        accepted.ShouldBeTrue();
        amount.ShouldBeGreaterThan(0m);
        problem.ShouldBeNull();
    }

    [Theory(DisplayName = "Any other amount should be refused with the reason")]
    [InlineData(null, "Enter an amount, like 10.00.", TestDisplayName = "nothing")]
    [InlineData("ten", "Enter an amount, like 10.00.", TestDisplayName = "words")]
    [InlineData("-5", "Enter an amount, like 10.00.", TestDisplayName = "a sign")]
    [InlineData("0", "Enter an amount above $0.00.", TestDisplayName = "zero")]
    [InlineData("10000", "The most you can enter is $9,999.99.", TestDisplayName = "over the limit")]
    [InlineData("1.005", "Use whole cents, like 10.00.", TestDisplayName = "part of a cent")]
    public void TryParseAmount_ShouldRefuse(string? text, string expected)
    {
        // Arrange

        // Act
        var accepted = FineDisplay.TryParseAmount(text, out _, out var problem);

        // Assert
        accepted.ShouldBeFalse();
        problem.ShouldBe(expected);
    }
}
