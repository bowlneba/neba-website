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
            services.AddScoped<FilingCandidateReader>();
            services.AddScoped<TaxYearReadinessReader>();
            services.AddScoped<FilingLock>();
            services.AddScoped<FilingActorReader>();
            services.AddScoped<TaxFilingAlerts>();
            services.AddScoped<VendorDraftChecker>();
            services.AddScoped<DraftDiscarder>();
            services.AddScoped<MailOrderer>();

            return services;
        }
    }
}