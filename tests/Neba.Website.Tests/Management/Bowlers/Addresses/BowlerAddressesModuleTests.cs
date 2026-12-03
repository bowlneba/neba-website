using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.Bowlers.Addresses;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

[UnitTest]
[Component("Website.Management.BowlerAddresses")]
public sealed class BowlerAddressesModuleTests
{
    [Fact(DisplayName = "Addresses should be a registered module in the Bowlers group, opened by the view permission")]
    public void Catalog_ShouldRegisterAddresses_WhenOutsideDevelopment()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.For(
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Production" });

        // Act
        var module = catalog.FindOwner(BowlerAddressesModule.Route);

        // Assert
        module.ShouldBe(BowlerAddressesModule.Module);
        module!.Name.ShouldBe("Addresses");
        module.Group.ShouldBe("Bowlers");
        module.Icon.ShouldBe("home_pin");
        module.Permission.ShouldBe(Permissions.ViewBowlerAddresses);
        catalog.FindOwner("/management/bowlers").ShouldBeNull();
    }

    [Fact(DisplayName = "The page's policy should be the module permission's")]
    public void Policy_ShouldMatchModulePermission_WhenDeclared()
    {
        // Arrange
        // Act
        var policy = BowlerAddressesModule.Policy;

        // Assert
        policy.ShouldBe(BowlerAddressesModule.Module.Permission.PolicyName);
    }

    [Theory(DisplayName = "The page's address should hold the filter, a page past the first and the open bowler")]
    [InlineData(BowlerAddressFilterValues.Unverified, 1, null, "/management/bowlers/addresses?filter=unverified", TestDisplayName = "First page")]
    [InlineData(BowlerAddressFilterValues.All, 3, null, "/management/bowlers/addresses?filter=all&page=3", TestDisplayName = "Later page")]
    [InlineData(BowlerAddressFilterValues.All, 1, "a b&c", "/management/bowlers/addresses?filter=all&bowler=a%20b%26c", TestDisplayName = "Escaped bowler")]
    public void Href_ShouldBuildAddress_WhenGivenParts(string filter, int page, string? bowlerId, string expected)
    {
        // Arrange
        // Act
        var href = BowlerAddressesModule.Href(filter, page, bowlerId);

        // Assert
        href.ShouldBe(expected);
    }
}
