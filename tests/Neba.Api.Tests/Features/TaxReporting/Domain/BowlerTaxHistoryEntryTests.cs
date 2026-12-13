using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class BowlerTaxHistoryEntryTests
{
    private static ErrorOr<BowlerTaxHistoryEntry> Create(string reason)
        => BowlerTaxHistoryEntry.Create(
            BowlerId.New(),
            TaxProfileAction.ManuallyVerified,
            reason,
            BowlerTaxProfileFactory.ValidActorId,
            BowlerTaxProfileFactory.ValidActorName,
            BowlerTaxProfileFactory.ValidAt);

    [Fact(DisplayName = "A reason should be trimmed")]
    public void Create_ShouldTrimReason()
    {
        // Arrange
        const string reason = "  Signed W-9  ";

        // Act
        var entry = Create(reason);

        // Assert
        entry.Value.Reason.ShouldBe("Signed W-9");
    }

    [Fact(DisplayName = "A reason of 500 characters should be kept")]
    public void Create_ShouldAcceptReason_WhenAtTheLimit()
    {
        // Arrange
        var reason = new string('x', 500);

        // Act
        var entry = Create(reason);

        // Assert
        entry.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "A reason of 501 characters should be refused")]
    public void Create_ShouldRefuseReason_WhenOverTheLimit()
    {
        // Arrange
        var reason = new string('x', 501);

        // Act
        var entry = Create(reason);

        // Assert
        entry.FirstError.ShouldBe(TinProfileErrors.ReasonTooLong);
    }

    [Fact(DisplayName = "A blank reason should be refused")]
    public void Create_ShouldRefuseReason_WhenBlank()
    {
        // Arrange
        const string reason = "   ";

        // Act
        var entry = Create(reason);

        // Assert
        entry.FirstError.ShouldBe(TinProfileErrors.ReasonRequired);
    }
}
