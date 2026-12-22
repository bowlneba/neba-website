using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.Seasons.OilPatterns;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class OilPatternsModuleTests
{
    [Fact(DisplayName = "Oil Patterns should be in Seasons, above Tax Reporting, and own its pages")]
    public void Catalog_ShouldRegisterOilPatterns_WhenBuilt()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var owner = catalog.FindOwner(OilPatternsModule.RecordHref("01JX0000000000000000000201"));
        var groups = catalog.Modules.Select(module => module.Group).ToList();

        // Assert
        owner.ShouldBe(OilPatternsModule.Module);
        catalog.FindOwner(OilPatternsModule.NewRoute).ShouldBe(OilPatternsModule.Module);
        OilPatternsModule.Module.Group.ShouldBe(ManagementGroups.Seasons);
        groups.IndexOf(ManagementGroups.Seasons).ShouldBeLessThan(groups.IndexOf(ManagementGroups.TaxReporting));
    }

    [Fact(DisplayName = "Each page policy should match its permission")]
    public void Policies_ShouldMatchPermissions_WhenDeclared()
    {
        // Arrange
        // Act
        string[] policies = [OilPatternsModule.Policy, OilPatternsModule.CreatePolicy];

        // Assert
        policies.ShouldBe([OilPatternsModule.Module.Permission.PolicyName, Permissions.CreateOilPatterns.PolicyName]);
    }
}
