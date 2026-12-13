using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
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

    [Fact(DisplayName = "UseTinStatusRefreshJob should register the status job every 30 minutes")]
    public void UseTinStatusRefreshJob_ShouldRegisterRecurringJob()
    {
        // Arrange
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.AddOrUpdateRecurring(
            "tin-refresh-pending", It.IsAny<RefreshPendingTinChecksJob>(), "*/30 * * * *"));
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(scheduler.Object);
        using var app = builder.Build();

        // Act
        app.UseTinStatusRefreshJob();

        // Assert
        scheduler.Invocations.ShouldHaveSingleItem();
    }
}
