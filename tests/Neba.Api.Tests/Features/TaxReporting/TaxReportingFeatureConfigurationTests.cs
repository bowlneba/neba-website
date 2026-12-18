using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.Api.Features.TaxReporting.PollConsent;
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
    [InlineData(typeof(MailOrderer), TestDisplayName = "Mail orderer")]
    [InlineData(typeof(FilingCandidateReader), TestDisplayName = "Filing candidates")]
    [InlineData(typeof(TinProfiles), TestDisplayName = "Profiles")]
    [InlineData(typeof(TinDifferenceAlerts), TestDisplayName = "Difference alerts")]
    [InlineData(typeof(TinCheckSubmitter), TestDisplayName = "Submitter")]
    [InlineData(typeof(TinCheckCandidates), TestDisplayName = "Candidates")]
    [InlineData(typeof(FormReadinessReader), TestDisplayName = "Form readiness")]
    [InlineData(typeof(TaxPayReader), TestDisplayName = "Pay reader")]
    [InlineData(typeof(TaxPayLock), TestDisplayName = "Pay lock")]
    [InlineData(typeof(TaxPayEntryCountReader), TestDisplayName = "Pay entry count reader")]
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

    [Fact(DisplayName = "AddTaxReporting should register one scoped amount source for each form")]
    public void AddTaxReporting_ShouldRegisterBothAmountSources()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTaxReporting();

        // Assert
        var sources = services.Where(d => d.ServiceType == typeof(ITaxFormAmountSource)).ToList();
        sources.ShouldAllBe(d => d.Lifetime == ServiceLifetime.Scoped);
        sources.Select(d => d.ImplementationType).ShouldBe([typeof(PrizeAmountSource), typeof(PayAmountSource)]);
    }

    [Fact(DisplayName = "UseTaxFilingJobs should add the recurring jobs with their schedules")]
    public void UseTaxFilingJobs_ShouldAddRecurringJobs()
    {
        // Arrange
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.AddOrUpdateRecurring("tax-consent-poll", It.IsAny<PollConsentJob>(), "0 12 * * *"))
            .Verifiable();
        scheduler
            .Setup(s => s.AddOrUpdateRecurring("tax-required-mail", It.IsAny<OrderRequiredMailJob>(), "0 14 * * *"))
            .Verifiable();
        scheduler
            .Setup(s => s.AddOrUpdateRecurring("tax-filed-earnings", It.IsAny<CheckFiledEarningsJob>(), "0 9 * * *"))
            .Verifiable();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(scheduler.Object);
        var app = builder.Build();

        // Act
        app.UseTaxFilingJobs();

        // Assert
        scheduler.VerifyAll();
    }
}