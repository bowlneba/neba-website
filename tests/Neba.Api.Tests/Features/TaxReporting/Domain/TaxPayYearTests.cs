using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxPayYearTests
{
    [Fact(DisplayName = "MarkComplete should keep the year, who and when")]
    public void MarkComplete_ShouldKeepYearWhoAndWhen()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var result = TaxPayYear.MarkComplete(2026, actor, TaxPayYearFactory.ValidCompletedAtUtc, hasWarnings: false, acknowledged: false);

        // Assert
        result.Value.TaxYear.ShouldBe(2026);
        result.Value.CompletedBy.ShouldBe(actor.Id);
        result.Value.CompletedByName.ShouldBe(actor.Name);
        result.Value.CompletedAtUtc.ShouldBe(TaxPayYearFactory.ValidCompletedAtUtc);
    }

    [Fact(DisplayName = "MarkComplete should return an error when the tax year is out of range")]
    public void MarkComplete_ShouldReturnError_WhenTaxYearIsOutOfRange()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var result = TaxPayYear.MarkComplete(1999, actor, TaxPayYearFactory.ValidCompletedAtUtc, hasWarnings: false, acknowledged: false);

        // Assert
        result.FirstError.ShouldBe(TaxPayErrors.YearInvalid);
    }

    [Fact(DisplayName = "MarkComplete should return WarningsNotAcknowledged when there are warnings and none were acknowledged")]
    public void MarkComplete_ShouldReturnError_WhenWarningsNotAcknowledged()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var result = TaxPayYear.MarkComplete(2026, actor, TaxPayYearFactory.ValidCompletedAtUtc, hasWarnings: true, acknowledged: false);

        // Assert
        result.FirstError.ShouldBe(TaxPayErrors.YearWarningsNotAcknowledged);
    }

    [Fact(DisplayName = "MarkComplete should succeed when there are warnings and they were acknowledged")]
    public void MarkComplete_ShouldSucceed_WhenWarningsAcknowledged()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var result = TaxPayYear.MarkComplete(2026, actor, TaxPayYearFactory.ValidCompletedAtUtc, hasWarnings: true, acknowledged: true);

        // Assert
        result.IsError.ShouldBeFalse();
    }
}
