using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Filing;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingModuleTests
{
    [Fact(DisplayName = "1099 Filing should be a registered Tax Reporting module, opened by the view permission")]
    public void Catalog_ShouldRegisterTaxFiling_WhenCreated()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(TaxFilingModule.Route);

        // Assert
        module.ShouldBe(TaxFilingModule.Module);
        module!.Name.ShouldBe("1099 Filing");
        module.Group.ShouldBe(ManagementGroups.TaxReporting);
        module.Route.ShouldBe("/management/tax/filing");
        module.Icon.ShouldBe("send");
        module.Permission.ShouldBe(Permissions.ViewTaxReadiness);
        TaxFilingModule.Policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
    }

    [Theory(DisplayName = "The page's address should carry the year and the form only when they are given and not the default")]
    [InlineData(null, null, "/management/tax/filing", TestDisplayName = "No year")]
    [InlineData(2026, null, "/management/tax/filing?year=2026", TestDisplayName = "A year")]
    [InlineData(2026, TaxFormValues.Misc1099, "/management/tax/filing?year=2026", TestDisplayName = "The default form is left out")]
    [InlineData(2026, TaxFormValues.Nec1099, "/management/tax/filing?year=2026&form=1099-nec", TestDisplayName = "NEC")]
    [InlineData(null, TaxFormValues.Nec1099, "/management/tax/filing?form=1099-nec", TestDisplayName = "NEC with no year")]
    public void Href_ShouldBuildAddress(int? year, string? form, string expected)
    {
        // Arrange
        // Act
        var href = TaxFilingModule.Href(year, form);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "A tax record opened from Filing should carry the way back")]
    public void TaxRecordHref_ShouldCarryOriginAndYear()
    {
        // Arrange
        // Act
        var href = TaxFilingModule.TaxRecordHref(TaxFilingHost.Pat, 2026, TaxFormValues.Misc1099);

        // Assert
        href.ShouldBe("/management/tax/earnings/tax-record/" + TaxFilingHost.Pat + "?from=filing&year=2026");
    }

    [Fact(DisplayName = "A tax record opened from the 1099-NEC view should carry the form back")]
    public void TaxRecordHref_ShouldCarryForm_WhenNec()
    {
        // Arrange
        // Act
        var href = TaxFilingModule.TaxRecordHref(TaxFilingHost.Pat, 2026, TaxFormValues.Nec1099);

        // Assert
        href.ShouldBe("/management/tax/earnings/tax-record/" + TaxFilingHost.Pat + "?from=filing&year=2026&form=1099-nec");
    }
}