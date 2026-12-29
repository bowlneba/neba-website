using System.Data;

using FluentValidation;

using Hangfire;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Series;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Legacy.BowlerMemberships;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Seasons.Complete;
using Neba.Api.Legacy.Sync;
using Neba.Api.Legacy.Tournaments;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.Api.Legacy.Tournaments.Stats;

namespace Neba.Api.Legacy;

internal static class LegacyConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddLegacy()
        {
            builder.Services
                .AddOptions<LegacySettings>()
                .Bind(builder.Configuration.GetSection("Legacy"))
                .Validate<IHostEnvironment>(
                    (settings, environment) => environment.IsDevelopment() || !string.IsNullOrWhiteSpace(settings.SsnPassphrase),
                    "Legacy:SsnPassphrase is required outside Development.")
                .Validate<IHostEnvironment>(
                    (settings, environment) => environment.IsDevelopment()
                        || (!string.IsNullOrWhiteSpace(settings.WriteUsername) && !string.IsNullOrWhiteSpace(settings.WritePassword)),
                    "Legacy:WriteUsername and Legacy:WritePassword are required outside Development.")
                .Validate(
                    settings => string.IsNullOrWhiteSpace(settings.WriteUsername)
                        || !string.Equals(
                            LegacyWriteConnectionFactory.LoginName(settings.WriteUsername),
                            LegacyWriteConnectionFactory.ReadUsername(settings.ConnectionString),
                            StringComparison.OrdinalIgnoreCase),
                    "Legacy:WriteUsername must not be the read login in Legacy:ConnectionString.")
                .ValidateOnStart();

            builder.Services.AddSingleton<LegacyDecryptor>();
            builder.Services.AddScoped<LegacyBowlerSsnImport>();
            builder.Services.AddSingleton<LegacyWriteConnectionFactory>();
            builder.Services.AddSingleton<ISoftwareAddressWriteBack, LegacySoftwareAddressWriteBack>();

            builder.Services.AddScoped<IDbConnection>(sp =>
                new SqlConnection(sp.GetRequiredService<IOptions<LegacySettings>>().Value.ConnectionString));

            // Locally the Legacy connection string is typically unset (no access to the Software's
            // database outside production) - only register the check when one is actually configured.
            if (HasConnectionString(builder.Configuration))
            {
                builder.Services.AddHealthChecks()
                    .AddSqlServer(
                        sp => sp.GetRequiredService<IOptions<LegacySettings>>().Value.ConnectionString,
                        name: "Software (nebamgmt-v3)",
                        tags: ["infrastructure", "legacy"]);
            }

            // Temporary, until the Placement Round is read from the website. Keyed: Series chooses between the two.
            builder.Services.AddKeyedScoped<IPlacementPlaySource, LegacyPlacementPlaySource>("software");

            builder.Services.AddScoped<ISoftwareStatsSource, LegacyStatsSource>();
            builder.Services.AddScoped<SeasonStatsComparison>();

            builder.Services.AddScoped<ISoftwareBowlerRefresh, LegacySoftwareBowlerRefresh>();

            builder.Services.AddScoped<IValidator<NewBowlerRequest>, NewBowlerRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateBowlerRequest>, UpdateBowlerRequestValidator>();
            builder.Services.AddScoped<IValidator<NewBowlerMembershipRequest>, NewBowlerMembershipRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateBowlerMembershipRequest>, UpdateBowlerMembershipRequestValidator>();
            builder.Services.AddScoped<IValidator<DeleteBowlerMembershipRequest>, DeleteBowlerMembershipRequestValidator>();
            builder.Services.AddScoped<IValidator<NewRegistrationRequest>, NewRegistrationRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateRegistrationRequest>, UpdateRegistrationRequestValidator>();
            builder.Services.AddScoped<IValidator<DeleteRegistrationRequest>, DeleteRegistrationRequestValidator>();
            builder.Services.AddScoped<IValidator<NewTournamentRequest>, NewTournamentRequestValidator>();
            builder.Services.AddScoped<IValidator<SyncSquadScoresRequest>, SyncSquadScoresRequestValidator>();
            builder.Services.AddScoped<IValidator<SyncMatchPlayRequest>, SyncMatchPlayRequestValidator>();
            builder.Services.AddScoped<IValidator<CompleteTournamentRequest>, CompleteTournamentRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateTournamentStatsRequest>, UpdateTournamentStatsRequestValidator>();
            builder.Services.AddScoped<IValidator<CompleteSeasonRequest>, CompleteSeasonRequestValidator>();

            return builder;
        }
    }

    extension(IEndpointRouteBuilder app)
    {
        public void MapLegacyGroup()
        {
            var group = app.MapGroup("/legacy")
                .AddEndpointFilter<LegacyApiKeyFilter>();

            group.MapLegacyEndpoints();
        }
    }

    extension(WebApplication app)
    {
        public void UseLegacyWeeklySync()
        {
            using var scope = app.Services.CreateScope();
            var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

            // Locally the Legacy connection string is usually unset (no access to the Software's
            // database); a job that can only fail every Monday is noise, so register it only when
            // the same condition AddLegacy() uses for the health check holds. Remove any job an
            // earlier config registered, or it keeps firing against the missing connection.
            if (!HasConnectionString(app.Configuration))
            {
                recurringJobs.RemoveIfExists(WeeklyLegacySync.RecurringJobId);
                return;
            }

            recurringJobs.AddOrUpdate<WeeklyLegacySyncJob>(
                WeeklyLegacySync.RecurringJobId,
                job => job.RunAsync(),
                WeeklyLegacySync.Cron,
                new RecurringJobOptions { TimeZone = LegacyTimeZones.Eastern });
        }

        /// <summary>
        /// Registers the SSN backfill for staff to start from the dashboard; it never fires on its own. Kept apart
        /// from <see cref="UseLegacyWeeklySync"/> so that method's tests are unchanged.
        /// </summary>
        public void UseLegacySsnBackfillJobs()
        {
            using var scope = app.Services.CreateScope();
            var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

            // Same gate as the weekly sync: with no Software database it could only fail.
            if (!HasConnectionString(app.Configuration))
            {
                recurringJobs.RemoveIfExists(BowlerSsnBackfillJob.DryRunRecurringJobId);
                recurringJobs.RemoveIfExists(BowlerSsnBackfillJob.RecurringJobId);
                return;
            }

            recurringJobs.AddOrUpdate<BowlerSsnBackfillJob>(
                BowlerSsnBackfillJob.DryRunRecurringJobId,
                job => job.RunAsync(true, CancellationToken.None),
                Cron.Never());

            recurringJobs.AddOrUpdate<BowlerSsnBackfillJob>(
                BowlerSsnBackfillJob.RecurringJobId,
                job => job.RunAsync(false, CancellationToken.None),
                Cron.Never());
        }
    }

    private static bool HasConnectionString(IConfiguration configuration)
        => !string.IsNullOrWhiteSpace(configuration.GetSection("Legacy")["ConnectionString"]);
}