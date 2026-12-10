using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TournamentEarningsRulesTests
{
    [Theory(DisplayName = "Counts should be true only for Completed and Truncated")]
    [InlineData("Scheduled", false, TestDisplayName = "Scheduled")]
    [InlineData("Completed", true, TestDisplayName = "Completed")]
    [InlineData("Truncated", true, TestDisplayName = "Truncated")]
    [InlineData("Cancelled", false, TestDisplayName = "Cancelled")]
    public void Counts_ShouldBeTrueOnlyForCompletedAndTruncated(string status, bool expected)
    {
        // Arrange
        var tournamentStatus = TournamentStatus.FromName(status);

        // Act
        var counts = TournamentEarningsRules.Counts(tournamentStatus);

        // Assert
        counts.ShouldBe(expected);
    }
}