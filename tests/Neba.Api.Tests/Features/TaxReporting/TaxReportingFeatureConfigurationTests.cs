using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxReportingFeatureConfigurationTests
{
    [Theory(DisplayName = "AddTaxReporting should register each TIN matching service as scoped")]
    [InlineData(typeof(TinSsnReader), TestDisplayName = "SSN reader")]
    [InlineData(typeof(FilingLock), TestDisplayName = "Filing lock")]
    [InlineData(typeof(FilingActorReader), TestDisplayName = "Filing actor")]
    [InlineData(typeof(TaxFilingAlerts), TestDisplayName = "Filing alerts")]
    [InlineData(typeof(VendorDraftChecker), TestDisplayName = "Draft checker")]
    [InlineData(typeof(DraftDiscarder), TestDisplayName = "Draft discarder")]
    [InlineData(typeof(FilingCandidateReader), TestDisplayName = "Filing candidates")]
    [InlineData(typeof(TinProfiles), TestDisplayName = "Profiles")]
    [InlineData(typeof(TinDifferenceAlerts), TestDisplayName = "Difference alerts")]
    [InlineData(typeof(TinCheckSubmitter), TestDisplayName = "Submitter")]
    [InlineData(typeof(TinCheckCandidates), TestDisplayName = "Candidates")]
    [InlineData(typeof(ITaxFormAmountSource), TestDisplayName = "Form amounts")]
    public void AddTaxReporting_ShouldRegisterTinServicesAsScoped(Type serviceType)
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTaxReporting();

        // Assert
        services.Single(d => d.ServiceType == serviceType).Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact(DisplayName = "AddTaxReporting should register YearlyEarningsReader, TaxYearReadinessReader and SsnOnFile as scoped")]
    public void AddTaxReporting_ShouldRegisterReadersAsScoped()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTaxReporting();

        // Assert
        services.Single(d => d.ServiceType == typeof(YearlyEarningsReader)).Lifetime.ShouldBe(ServiceLifetime.Scoped);
        services.Single(d => d.ServiceType == typeof(TaxYearReadinessReader)).Lifetime.ShouldBe(ServiceLifetime.Scoped);
        services.Single(d => d.ServiceType == typeof(SsnOnFile)).Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }
}