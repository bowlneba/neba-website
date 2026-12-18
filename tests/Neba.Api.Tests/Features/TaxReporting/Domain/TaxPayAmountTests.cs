using ErrorOr;

using System.Globalization;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxPayAmountTests
{
    [Theory(DisplayName = "Create should refuse an amount that is not above zero, in whole cents and within the maximum")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-0.01", TestDisplayName = "Negative")]
    [InlineData("10.001", TestDisplayName = "More than two decimals")]
    [InlineData("10000000.00", TestDisplayName = "Above the maximum")]
    public void Create_ShouldReturnError_WhenAmountIsInvalid(string amount)
    {
        // Arrange
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        // Act
        var result = TaxPayAmount.Create(BowlerId.New(), TaxPayAmountFactory.ValidTaxYear, value, FilingActorFactory.CreateWithoutTwoFactor(), 40, TaxPayAmountFactory.ValidEnteredAtUtc, isDeceased: false);

        // Assert
        result.FirstError.ShouldBe(TaxPayErrors.AmountInvalid);
    }

    [Theory(DisplayName = "Create should accept the smallest and the largest amount")]
    [InlineData("0.01", TestDisplayName = "Smallest")]
    [InlineData("9999999.99", TestDisplayName = "Largest")]
    public void Create_ShouldAcceptAmount_WhenAtTheLimit(string amount)
    {
        // Arrange
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        // Act
        var result = TaxPayAmount.Create(BowlerId.New(), TaxPayAmountFactory.ValidTaxYear, value, FilingActorFactory.CreateWithoutTwoFactor(), 40, TaxPayAmountFactory.ValidEnteredAtUtc, isDeceased: false);

        // Assert
        result.Value.Amount.ShouldBe(value);
    }

    [Fact(DisplayName = "Create should throw when the entry count is negative")]
    public void Create_ShouldThrow_WhenEntryCountIsNegative()
    {
        // Arrange

        // Act
        static ErrorOr<TaxPayAmount> Act() => TaxPayAmount.Create(BowlerId.New(), TaxPayAmountFactory.ValidTaxYear, TaxPayAmountFactory.ValidAmount, FilingActorFactory.CreateWithoutTwoFactor(), -1, TaxPayAmountFactory.ValidEnteredAtUtc, isDeceased: false);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(() => Act());
    }

    [Theory(DisplayName = "Create should return an error when the tax year is out of range")]
    [InlineData(1999, TestDisplayName = "Before 2000")]
    [InlineData(2101, TestDisplayName = "After 2100")]
    public void Create_ShouldReturnError_WhenTaxYearIsOutOfRange(int year)
    {
        // Arrange

        // Act
        var result = TaxPayAmount.Create(BowlerId.New(), year, TaxPayAmountFactory.ValidAmount, FilingActorFactory.CreateWithoutTwoFactor(), 40, TaxPayAmountFactory.ValidEnteredAtUtc, isDeceased: false);

        // Assert
        result.FirstError.ShouldBe(TaxPayErrors.YearInvalid);
    }

    [Fact(DisplayName = "Create should store who entered it, when and the entry count")]
    public void Create_ShouldStoreWhoEnteredItAndWhen()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();
        var bowlerId = BowlerId.New();

        // Act
        var result = TaxPayAmount.Create(bowlerId, 2026, 250m, actor, 37, TaxPayAmountFactory.ValidEnteredAtUtc, isDeceased: false);

        // Assert
        result.Value.BowlerId.ShouldBe(bowlerId);
        result.Value.TaxYear.ShouldBe(2026);
        result.Value.EnteredBy.ShouldBe(actor.Id);
        result.Value.EnteredByName.ShouldBe(actor.Name);
        result.Value.EnteredAtUtc.ShouldBe(TaxPayAmountFactory.ValidEnteredAtUtc);
        result.Value.EntryCountWhenSet.ShouldBe(37);
    }

    [Fact(DisplayName = "ChangeAmount should report a change when the value differs")]
    public void ChangeAmount_ShouldReportChange_WhenValueDiffers()
    {
        // Arrange
        var pay = TaxPayAmountFactory.Create(amount: 100m);
        var actor = FilingActorFactory.Create(id: "01JYYYYYYYYYYYYYYYYYYYYYYY", name: "other@example.com");

        // Act
        var result = pay.ChangeAmount(200m, actor, 55, TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(1));

        // Assert
        result.Value.ShouldBeTrue();
        pay.Amount.ShouldBe(200m);
    }

    [Fact(DisplayName = "ChangeAmount should report no change when the value is the same")]
    public void ChangeAmount_ShouldReportNoChange_WhenValueIsSame()
    {
        // Arrange
        var pay = TaxPayAmountFactory.Create(amount: 100m);
        var actor = FilingActorFactory.Create(id: "01JYYYYYYYYYYYYYYYYYYYYYYY", name: "other@example.com");

        // Act
        var result = pay.ChangeAmount(100m, actor, 55, TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(1));

        // Assert
        result.Value.ShouldBeFalse();
    }

    [Fact(DisplayName = "ChangeAmount should refresh the count and the entered-by stamps even when the value is the same")]
    public void ChangeAmount_ShouldRefreshStamps_WhenValueIsSame()
    {
        // Arrange
        var pay = TaxPayAmountFactory.Create(amount: 100m);
        var actor = FilingActorFactory.Create(id: "01JYYYYYYYYYYYYYYYYYYYYYYY", name: "other@example.com");

        // Act
        var result = pay.ChangeAmount(100m, actor, 55, TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(1));

        // Assert
        result.IsError.ShouldBeFalse();
        pay.EntryCountWhenSet.ShouldBe(55);
        pay.EnteredBy.ShouldBe(actor.Id);
        pay.EnteredByName.ShouldBe(actor.Name);
        pay.EnteredAtUtc.ShouldBe(TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(1));
    }

    [Fact(DisplayName = "ChangeAmount should return an error and keep the row when the new amount is not above zero")]
    public void ChangeAmount_ShouldReturnError_WhenAmountIsZero()
    {
        // Arrange
        var pay = TaxPayAmountFactory.Create(amount: 100m);
        var actor = FilingActorFactory.Create(id: "01JYYYYYYYYYYYYYYYYYYYYYYY", name: "other@example.com");

        // Act
        var result = pay.ChangeAmount(0m, actor, 55, TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(1));

        // Assert
        result.FirstError.ShouldBe(TaxPayErrors.AmountInvalid);
        pay.Amount.ShouldBe(100m);
        pay.EntryCountWhenSet.ShouldBe(TaxPayAmountFactory.ValidEntryCountWhenSet);
    }

    [Fact(DisplayName = "RecordChange should carry the old and new amount")]
    public void RecordChange_ShouldCarryOldAndNewAmount()
    {
        // Arrange
        var pay = TaxPayAmountFactory.Create(amount: 200m);

        // Act
        var change = pay.RecordChange(100m);

        // Assert
        change.OldAmount.ShouldBe(100m);
        change.NewAmount.ShouldBe(200m);
        change.EntryCount.ShouldBe(pay.EntryCountWhenSet);
        change.ChangedBy.ShouldBe(pay.EnteredBy);
        change.ChangedAtUtc.ShouldBe(pay.EnteredAtUtc);
    }

    [Fact(DisplayName = "Remove should carry the old amount and no new amount")]
    public void Remove_ShouldCarryOldAmountOnly()
    {
        // Arrange
        var pay = TaxPayAmountFactory.Create(amount: 200m);
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var change = pay.Remove(actor, 41, TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(2));

        // Assert
        change.OldAmount.ShouldBe(200m);
        change.NewAmount.ShouldBeNull();
        change.EntryCount.ShouldBe(41);
        change.ChangedAtUtc.ShouldBe(TaxPayAmountFactory.ValidEnteredAtUtc.AddDays(2));
    }

    [Fact(DisplayName = "Create should refuse a deceased bowler")]
    public void Create_ShouldReturnError_WhenBowlerIsDeceased()
    {
        // Arrange
        var bowlerId = BowlerId.New();

        // Act
        var result = TaxPayAmount.Create(
            bowlerId, TaxPayAmountFactory.ValidTaxYear, TaxPayAmountFactory.ValidAmount,
            FilingActorFactory.CreateWithoutTwoFactor(), 40, TaxPayAmountFactory.ValidEnteredAtUtc, isDeceased: true);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.BowlerNotSelectable(bowlerId).Code);
    }
}