using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Management.Bowlers.Fines;
using Neba.Website.Server.Management.Bowlers.Membership;
using Neba.Website.Server.Management.BowlingCenters;

namespace Neba.Website.Tests.Management.BowlingCenters;

[UnitTest]
[Component("Website.Management.BowlingCenters")]
public sealed class BowlingCentersModuleTests
{
    [Fact(DisplayName = "Bowling Centers should be registered after the Bowlers group, with no group, and own its record pages")]
    public void Catalog_ShouldRegisterCenters_WhenBuilt()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(BowlingCentersModule.RecordHref("12345"));

        // Assert
        catalog.Modules.Take(4).ShouldBe(
            [BowlerAddressesModule.Module, MembershipModule.Module, FinesModule.Module, BowlingCentersModule.Module]);
        module.ShouldBe(BowlingCentersModule.Module);
        module!.Group.ShouldBeNull();
        module.Route.ShouldBe("/management/bowling-centers");
        module.Icon.ShouldBe("domain");
        module.Permission.ShouldBe(Permissions.ViewBowlingCenters);
    }

    [Fact(DisplayName = "The pages' policy should be the module permission's")]
    public void Policy_ShouldMatchModulePermission_WhenDeclared()
    {
        // Arrange
        var permission = BowlingCentersModule.Module.Permission;

        // Act
        const string policy = BowlingCentersModule.Policy;

        // Assert
        policy.ShouldBe(permission.PolicyName);
    }

    [Theory(DisplayName = "A status should get the pill that fits it")]
    [InlineData("Open", "mgmt-pill-good", TestDisplayName = "Open")]
    [InlineData("Uncertified", "mgmt-pill-warn", TestDisplayName = "Uncertified")]
    [InlineData("Closed", null, TestDisplayName = "Closed")]
    public void StatusPillClass_ShouldMatchStatus_WhenAsked(string status, string? expected)
    {
        // Arrange
        // Act
        var result = BowlingCentersModule.StatusPillClass(status);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact(DisplayName = "A record address should escape the certification number")]
    public void RecordHref_ShouldEscapeNumber_WhenBuilt()
    {
        // Arrange
        // Act
        var href = BowlingCentersModule.RecordHref("a b/c");

        // Assert
        href.ShouldBe("/management/bowling-centers/a%20b%2Fc");
    }
}