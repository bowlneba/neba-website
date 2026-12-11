using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Bowlers.Membership;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipModuleTests
{
    [Fact(DisplayName = "The page's policy should be the Memberships.View permission's")]
    public void Policy_ShouldMatchPermission()
    {
        // Arrange

        // Act
        const string policy = MembershipModule.Policy;

        // Assert
        policy.ShouldBe(Permissions.ViewMemberships.PolicyName);
        MembershipModule.Module.Permission.ShouldBe(Permissions.ViewMemberships);
    }

    [Fact(DisplayName = "Href should leave out the year and types by default")]
    public void Href_ShouldBeRoute_WhenNoYearOrTypes()
    {
        // Arrange

        // Act
        var href = MembershipModule.Href(null);

        // Assert
        href.ShouldBe("/management/membership");
    }

    [Fact(DisplayName = "Href should carry the year and every excluded type")]
    public void Href_ShouldCarryYearAndTypes()
    {
        // Arrange

        // Act
        var href = MembershipModule.Href(2025, ["NEW", "TIME_HONORED"]);

        // Assert
        href.ShouldBe("/management/membership?year=2025&excludeType=NEW&excludeType=TIME_HONORED");
    }

    [Theory(DisplayName = "NotRenewedHref should add the page only after the first")]
    [InlineData(1, "/management/membership/not-renewed?year=2026", TestDisplayName = "First page")]
    [InlineData(2, "/management/membership/not-renewed?year=2026&page=2", TestDisplayName = "Second page")]
    public void NotRenewedHref_ShouldAddLaterPages(int page, string expected)
    {
        // Arrange

        // Act
        var href = MembershipModule.NotRenewedHref(2026, page);

        // Assert
        href.ShouldBe(expected);
    }
}