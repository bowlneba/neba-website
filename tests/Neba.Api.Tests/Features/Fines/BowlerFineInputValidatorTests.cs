using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines;

[UnitTest]
[Component("Fines")]
public sealed class BowlerFineInputValidatorTests
{
    [Fact(DisplayName = "Validate should accept a fine at its limits")]
    public void Validate_ShouldSucceed_AtLimits()
    {
        // Arrange
        var input = BowlerFineInputFactory.Create(
            amount: FineLimits.MaxAmount, note: new string('a', FineLimits.MaxNoteLength));

        // Act
        var result = new BowlerFineInputValidator().Validate(input);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse an amount that cannot be charged")]
    [InlineData("0", "BowlerFineInput.AmountNotPositive", TestDisplayName = "zero")]
    [InlineData("10000", "BowlerFineInput.AmountTooLarge", TestDisplayName = "too large")]
    [InlineData("1.005", "BowlerFineInput.AmountNotWholeCents", TestDisplayName = "part of a cent")]
    public void Validate_ShouldFail_WhenAmountIsInvalid(string amount, string errorCode)
    {
        // Arrange
        var input = BowlerFineInputFactory.Create(amount: decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));

        // Act
        var result = new BowlerFineInputValidator().Validate(input);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == errorCode);
    }

    [Theory(DisplayName = "Validate should refuse a bad ID or a long note")]
    [InlineData("abc", null, 0, "BowlerFineInput.FineTemplateIdInvalidFormat", TestDisplayName = "fine")]
    [InlineData(null, "abc", 0, "BowlerFineInput.SquadIdInvalidFormat", TestDisplayName = "squad")]
    [InlineData(null, null, 1001, "BowlerFineInput.NoteTooLong", TestDisplayName = "note")]
    public void Validate_ShouldFail_WhenTextIsInvalid(string? fineTemplateId, string? squadId, int noteLength, string errorCode)
    {
        // Arrange
        var input = BowlerFineInputFactory.Create(fineTemplateId, squadId: squadId, note: new string('a', noteLength));

        // Act
        var result = new BowlerFineInputValidator().Validate(input);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == errorCode);
    }
}
