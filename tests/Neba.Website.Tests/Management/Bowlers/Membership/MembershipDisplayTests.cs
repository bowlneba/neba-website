using Neba.Api.Contracts.Memberships;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;
using Neba.Website.Server.Management.Bowlers.Membership;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipDisplayTests
{
    [Theory(DisplayName = "Standing should say how the total compares with the year before")]
    [InlineData(987, 952, "members in 2026, 35 ahead of 2025 on the same date", TestDisplayName = "Ahead")]
    [InlineData(900, 1952, "members in 2026, 1,052 behind 2025 on the same date", TestDisplayName = "Behind")]
    [InlineData(987, 987, "members in 2026, the same as 2025 on the same date", TestDisplayName = "Same")]
    [InlineData(1, null, "member in 2026. No 2025 memberships to compare.", TestDisplayName = "One member, no prior year")]
    public void Standing_ShouldDescribeComparison(int total, int? prior, string expected)
    {
        // Arrange

        // Act
        var text = MembershipDisplay.Standing(2026, total, prior);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "NoMembers should say no memberships for the year")]
    public void NoMembers_ShouldNameTheYear()
    {
        // Arrange

        // Act
        var text = MembershipDisplay.NoMembers(2026);

        // Assert
        text.ShouldBe("No 2026 memberships yet.");
    }

    [Fact(DisplayName = "AllTypesOffMessage should tell the user to turn a type on")]
    public void AllTypesOffMessage_ShouldTellUserToTurnTypeOn()
    {
        // Arrange

        // Act
        const string text = MembershipDisplay.AllTypesOffMessage;

        // Assert
        text.ShouldBe("No members to show. Turn on a membership type.");
    }

    [Fact(DisplayName = "NobodyToList should say there is no year before")]
    public void NobodyToList_ShouldSayNoPriorYear()
    {
        // Arrange

        // Act
        var text = MembershipDisplay.NobodyToList(2026, priorYear: null);

        // Assert
        text.ShouldBe("There are no 2025 memberships to renew.");
    }

    [Theory(DisplayName = "NobodyToList should tell missing statistics from everyone renewing")]
    [InlineData(false, "No tournament statistics for 2025, so no one can be listed.", TestDisplayName = "No statistics")]
    [InlineData(true, "Everyone who bowled 3 or more tournaments in 2025 has renewed.", TestDisplayName = "All renewed")]
    public void NobodyToList_ShouldUseStatisticsFlag(bool hasStatistics, string expected)
    {
        // Arrange
        var prior = MembershipYearResponseFactory.Create(year: 2025, isCurrent: false, hasSeasonStatistics: hasStatistics);

        // Act
        var text = MembershipDisplay.NobodyToList(2026, prior);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "YearlyTypes should list the six yearly types, active ones first")]
    public void YearlyTypes_ShouldListActiveFirst()
    {
        // Arrange

        // Act
        var types = MembershipDisplay.YearlyTypes;

        // Assert
        types.ShouldBe(
        [
            MembershipType.New, MembershipType.Renewal, MembershipType.Military, MembershipType.Honorary,
            MembershipType.TimeHonored, MembershipType.Courtesy
        ]);
    }
}