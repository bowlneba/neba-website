using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.Api.Features.TaxReporting.PollConsent;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxReportingFeatureConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddTaxReporting()
        {
            services.AddScoped<SsnOnFile>();
            services.AddScoped<TinSsnReader>();
            services.AddScoped<TinProfiles>();
            services.AddScoped<TinDifferenceAlerts>();
            services.AddScoped<TinCheckSubmitter>();
            services.AddScoped<ITaxFormAmountSource, PrizeAmountSource>();
            services.AddScoped<ITaxFormAmountSource, PayAmountSource>();
            services.AddScoped<TinCheckCandidates>();
            services.AddScoped<YearlyEarningsReader>();
            services.AddScoped<FilingCandidateReader>();
            services.AddScoped<TaxYearReadinessReader>();
            services.AddScoped<FormReadinessReader>();
            services.AddScoped<TaxPayEntryCountReader>();
            services.AddScoped<TaxPayReader>();
            services.AddScoped<FilingLock>();
            services.AddScoped<TaxPayLock>();
            services.AddScoped<FilingActorReader>();
            services.AddScoped<TaxFilingAlerts>();
            services.AddScoped<VendorDraftChecker>();
            services.AddScoped<DraftDiscarder>();
            services.AddScoped<MailOrderer>();

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>The daily filing jobs. The status refresh turns itself on when there is work.</summary>
        public void UseTaxFilingJobs()
        {
            using var scope = app.Services.CreateScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<IBackgroundJobScheduler>();

            scheduler.AddOrUpdateRecurring(PollConsentJob.RecurringJobId, new PollConsentJob(), PollConsentJob.Cron);
            scheduler.AddOrUpdateRecurring(
                OrderRequiredMailJob.RecurringJobId, new OrderRequiredMailJob(), OrderRequiredMailJob.Cron);
            scheduler.AddOrUpdateRecurring(
                CheckFiledEarningsJob.RecurringJobId, new CheckFiledEarningsJob(), CheckFiledEarningsJob.Cron);
        }
    }
}