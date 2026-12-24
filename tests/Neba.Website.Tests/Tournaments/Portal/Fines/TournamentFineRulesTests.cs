using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal.Fines;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class TournamentFineRulesTests
{
    private static readonly DateOnly Start = new(2027, 1, 9);

    [Theory(DisplayName = "A scheduled or truncated tournament should block giving and paying only before it starts")]
    [InlineData("Scheduled", -1, false, TestDisplayName = "scheduled, the day before")]
    [InlineData("Scheduled", 0, true, TestDisplayName = "scheduled, the first day")]
    [InlineData("Scheduled", 1, true, TestDisplayName = "scheduled, the day after")]
    [InlineData("Truncated", -1, false, TestDisplayName = "truncated, the day before")]
    [InlineData("Truncated", 0, true, TestDisplayName = "truncated, the first day")]
    [InlineData("Truncated", 1, true, TestDisplayName = "truncated, the day after")]
    public void For_ShouldFollowTheStartDate(string status, int daysFromStart, bool allowed)
    {
        // Arrange

        // Act
        var rules = TournamentFineRules.For(status, Start, Start.AddDays(daysFromStart));

        // Assert
        rules.WhyNoGive.ShouldBe(allowed ? null : "Fines can be given from January 9, the first day.");
        rules.WhyNoPay.ShouldBe(allowed ? null : "Fines can be paid here from January 9, the first day.");
        rules.WhyNoUndo.ShouldBeNull();
        rules.PaysInManagement.ShouldBeFalse();
    }

    [Theory(DisplayName = "A complete tournament should take fines but no payments, on any day")]
    [InlineData(-1, TestDisplayName = "before")]
    [InlineData(1, TestDisplayName = "after")]
    public void For_ShouldClosePayments_WhenComplete(int daysFromStart)
    {
        // Arrange

        // Act
        var rules = TournamentFineRules.For("Completed", Start, Start.AddDays(daysFromStart));

        // Assert
        rules.WhyNoGive.ShouldBeNull();
        rules.WhyNoPay.ShouldNotBeNull();
        rules.WhyNoUndo.ShouldNotBeNull();
        rules.PaysInManagement.ShouldBeTrue();
    }

    [Theory(DisplayName = "A cancelled tournament should take no fines or payments but allow undo")]
    [InlineData(-1, TestDisplayName = "before")]
    [InlineData(1, TestDisplayName = "after")]
    public void For_ShouldBlock_WhenCancelled(int daysFromStart)
    {
        // Arrange

        // Act
        var rules = TournamentFineRules.For("Cancelled", Start, Start.AddDays(daysFromStart));

        // Assert
        rules.WhyNoGive.ShouldNotBeNull();
        rules.WhyNoPay.ShouldNotBeNull();
        rules.WhyNoUndo.ShouldBeNull();
    }
}
