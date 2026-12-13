using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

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
            services.AddScoped<TinCheckCandidates>();
            services.AddScoped<YearlyEarningsReader>();
            services.AddScoped<TaxYearReadinessReader>();

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>Registers the recurring job that polls for TIN check answers.</summary>
        public void UseTinStatusRefreshJob()
        {
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<IBackgroundJobScheduler>().AddOrUpdateRecurring(
                RefreshPendingTinChecksJob.RecurringJobId,
                new RefreshPendingTinChecksJob(),
                RefreshPendingTinChecksJob.Cron);
        }
    }
}