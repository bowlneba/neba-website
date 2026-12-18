using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Management.TaxReporting.Pay;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayModuleTests
{
    private static ClaimsPrincipal User(params Permissions[] permissions)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test"));

    [Fact(DisplayName = "Pay should be a registered module in the Tax Reporting group, opened by the view permission")]
    public void Catalog_ShouldRegisterTaxPay_WhenCreated()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(TaxPayModule.Route);

        // Assert
        module.ShouldBe(TaxPayModule.Module);
        module!.Name.ShouldBe("Pay");
        module.Group.ShouldBe(ManagementGroups.TaxReporting);
        module.Route.ShouldBe("/management/tax/pay");
        module.Icon.ShouldBe("payments"); // unverified in the loaded font (plan, Not verified)
        module.Permission.ShouldBe(Permissions.ViewTaxReadiness);
    }

    [Fact(DisplayName = "The Tax Reporting group should list Earnings, Pay, then 1099 Filing")]
    public void Catalog_ShouldPlacePayBetweenEarningsAndFiling()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var names = catalog.Modules.Where(module => module.Group == ManagementGroups.TaxReporting).Select(module => module.Name);

        // Assert
        names.ShouldBe(["Earnings", "Pay", "1099 Filing"]);
    }

    [Fact(DisplayName = "The page's policy should be the Tax.ViewReadiness permission's, never Tax.EnterPay")]
    public void Policy_ShouldMatchModulePermission_WhenDeclared()
    {
        // Arrange
        // Act
        const string policy = TaxPayModule.Policy;

        // Assert
        policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
        policy.ShouldBe(TaxPayModule.Module.Permission.PolicyName);
        policy.ShouldNotBe(Permissions.EnterTaxPay.PolicyName);
    }

    [Theory(DisplayName = "The page's address should carry the year only when given")]
    [InlineData(null, "/management/tax/pay", TestDisplayName = "No year")]
    [InlineData(2026, "/management/tax/pay?year=2026", TestDisplayName = "A year")]
    [InlineData(2025, "/management/tax/pay?year=2025", TestDisplayName = "Another year")]
    public void Href_ShouldBuildAddress(int? year, string expected)
    {
        // Arrange
        // Act
        var href = TaxPayModule.Href(year);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "Each Tax Reporting address should belong to its own module, and an address that only starts like Pay to none")]
    public void FindOwner_ShouldKeepTaxModulesApart()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var owners = new[]
        {
            catalog.FindOwner("/management/tax/pay"),
            catalog.FindOwner("/management/tax/pay/below"),
            catalog.FindOwner("/management/tax/filing"),
            catalog.FindOwner("/management/tax/earnings"),
            catalog.FindOwner("/management/tax/payroll"),
        };

        // Assert
        owners.ShouldBe([TaxPayModule.Module, TaxPayModule.Module, TaxFilingModule.Module, TaxEarningsModule.Module, null]);
    }

    [Fact(DisplayName = "Tax.EnterPay alone should open no module, since it opens no page")]
    public void Catalog_ShouldNotOpenAnyModule_ForEnterPayAlone()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();
        var user = User(Permissions.EnterTaxPay);

        // Act
        var visible = catalog.VisibleTo(user);

        // Assert
        visible.ShouldBeEmpty();
        catalog.AnyVisibleTo(user).ShouldBeFalse();
    }

    [Fact(DisplayName = "Tax.ViewReadiness should open Pay")]
    public void Catalog_ShouldOpenPay_ForViewReadiness()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.ViewTaxReadiness));

        // Assert
        visible.ShouldContain(TaxPayModule.Module);
    }
}
