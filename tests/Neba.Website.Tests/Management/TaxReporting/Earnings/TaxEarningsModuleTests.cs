using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxEarningsModuleTests
{
    [Fact(DisplayName = "1099 Earnings should be a registered module in the Tax Reporting group, opened by the view permission")]
    public void Catalog_ShouldRegisterTaxEarnings_WhenCreated()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(TaxEarningsModule.Route);

        // Assert
        module.ShouldBe(TaxEarningsModule.Module);
        module!.Name.ShouldBe("1099 Earnings");
        module.Group.ShouldBe("Tax Reporting");
        module.Group.ShouldBe(ManagementGroups.TaxReporting);
        module.Route.ShouldBe("/management/tax/earnings");
        module.Icon.ShouldBe("receipt_long");
        module.Permission.ShouldBe(Permissions.ViewTaxReadiness);
        catalog.FindOwner("/management/tax").ShouldBeNull();
    }

    [Fact(DisplayName = "The page's policy should be the Tax.ViewReadiness permission's")]
    public void Policy_ShouldMatchModulePermission_WhenDeclared()
    {
        // Arrange
        // Act
        const string policy = TaxEarningsModule.Policy;

        // Assert
        policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
        policy.ShouldBe(TaxEarningsModule.Module.Permission.PolicyName);
    }

    [Theory(DisplayName = "The page's address should hold only the year, filter and page that differ from the defaults")]
    [InlineData(null, YearlyEarningsFilterValues.All, 1, "/management/tax/earnings", TestDisplayName = "No year, all defaults")]
    [InlineData(2026, YearlyEarningsFilterValues.All, 1, "/management/tax/earnings?year=2026", TestDisplayName = "A year")]
    [InlineData(2026, YearlyEarningsFilterValues.AtOrOver, 1, "/management/tax/earnings?year=2026&filter=atOrOver", TestDisplayName = "A filter")]
    [InlineData(2026, YearlyEarningsFilterValues.All, 3, "/management/tax/earnings?year=2026&page=3", TestDisplayName = "A later page")]
    [InlineData(2025, YearlyEarningsFilterValues.AtOrOverNoSsn, 2, "/management/tax/earnings?year=2025&filter=atOrOverNoSsn&page=2", TestDisplayName = "All three")]
    [InlineData(null, YearlyEarningsFilterValues.LeftOut, 1, "/management/tax/earnings?filter=leftOut", TestDisplayName = "A filter with no year")]
    public void Href_ShouldBuildAddress_WhenGivenParts(int? year, string filter, int page, string expected)
    {
        // Arrange
        // Act
        var href = TaxEarningsModule.Href(year, filter, page);

        // Assert
        href.ShouldBe(expected);
    }

    [Theory(DisplayName = "Href should carry the TIN status and the differences view")]
    [InlineData(YearlyEarningsFilterValues.All, "failed", "/management/tax/earnings?year=2026&tinStatus=failed", TestDisplayName = "TIN status")]
    [InlineData(TaxEarningsModule.DiffersView, null, "/management/tax/earnings?year=2026&filter=differs", TestDisplayName = "Differences")]
    public void Href_ShouldCarryTinParts(string filter, string? tinStatus, string expected)
    {
        // Arrange
        // Act
        var href = TaxEarningsModule.Href(2026, filter, tinStatus: tinStatus);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "Href's defaults should be all and the first page")]
    public void Href_ShouldUseAllAndFirstPage_WhenOnlyYearGiven()
    {
        // Arrange
        // Act
        var href = TaxEarningsModule.Href(2026);

        // Assert
        href.ShouldBe("/management/tax/earnings?year=2026");
    }

    [Fact(DisplayName = "A bowler's tax record should sit under the module's route")]
    public void TaxRecordHref_ShouldSitUnderTheRoute()
    {
        // Arrange
        const string bowlerId = "01JSTX1234567890ABCDEFGHJK";

        // Act
        var href = TaxEarningsModule.TaxRecordHref(bowlerId);

        // Assert
        href.ShouldBe("/management/tax/earnings/tax-record/" + bowlerId);
    }
}
