using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxReportingFeatureConfigurationTests
{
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
