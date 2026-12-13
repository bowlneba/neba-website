using ErrorOr;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TinProfileErrorsTests
{
    [Fact(DisplayName = "State refusals should be conflicts and bad input a validation error")]
    public void Errors_ShouldUseTheTypeForTheirCause()
    {
        // Arrange
        Error[] conflicts = [TinProfileErrors.NoSsn, TinProfileErrors.CheckPending, TinProfileErrors.NoCredit];
        Error[] invalid = [TinProfileErrors.LegalNameUnchanged, TinProfileErrors.ReasonRequired, TinProfileErrors.ReasonTooLong];

        // Act
        var conflictTypes = conflicts.Select(error => error.Type).Distinct();
        var invalidTypes = invalid.Select(error => error.Type).Distinct();

        // Assert
        conflictTypes.ShouldBe([ErrorType.Conflict]);
        invalidTypes.ShouldBe([ErrorType.Validation]);
    }

    [Fact(DisplayName = "NoTriesLeft should carry the time to try again")]
    public void NoTriesLeft_ShouldCarryTheRetryTime()
    {
        // Arrange
        var retryAt = BowlerTaxProfileFactory.ValidAt;

        // Act
        var error = TinProfileErrors.NoTriesLeft(retryAt);

        // Assert
        error.Type.ShouldBe(ErrorType.Conflict);
        error.Metadata.ShouldNotBeNull()["CanTryAgainAtUtc"].ShouldBe(retryAt);
    }
}
