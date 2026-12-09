using System.Reflection;

using Audit.AzureStorageTables.ConfigurationApi;
using Audit.AzureStorageTables.Providers;
using Audit.Core;
using Audit.Hangfire;

using Hangfire;
using Hangfire.Community.Dashboard.JobsInsights;
using Hangfire.Console;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;

using Microsoft.Extensions.Options;

using Neba.Api.Auditing;
using Neba.Api.Discord;
using Neba.Api.Security;

using Npgsql;

namespace Neba.Api.BackgroundJobs;

internal static class BackgroundJobsConfiguration
{
    internal const string JobAuditTableName = "JobAuditEvents";

    /// <summary>Where the dashboard is mapped. <see cref="DashboardTriggerActorFilter"/> reads it too.</summary>
    internal const string DashboardPath = "/background-jobs";

    /// <summary>
    /// Builds the data provider that stores Hangfire job audit events in Azure Table Storage.
    /// </summary>
    /// <remarks>
    /// Wrapped in <see cref="ResilientAuditDataProvider"/>, like every other audit path: a storage
    /// failure (or an event too big for one table entity) becomes a logged warning and a Discord
    /// alert instead of an exception thrown out of the job filter.
    /// <para>
    /// <paramref name="tableName"/> exists for tests. Audit.NET caches each <c>TableClient</c> in a static
    /// dictionary keyed by table name alone, so two test containers that both use the default name end up
    /// sharing whichever container's client was cached first.
    /// </para>
    /// </remarks>
    internal static IAuditDataProvider CreateJobAuditDataProvider(
        string? tablesConnection,
        IDiscordNotifier discordNotifier,
        ILogger<ResilientAuditDataProvider> logger,
        string tableName = JobAuditTableName)
    {
        var tableProvider = new AzureTableDataProvider(azureConfig => azureConfig
            // ConfigureConnection (not ConnectionString) - the "tables" connection
            // string resolves to a bare storage endpoint URI in production (auth via
            // managed identity), not a Key=Value connection string. See the matching
            // extension and comment in AuditingConfiguration.cs.
            .ConfigureConnection(tablesConnection)
            .TableName(_ => tableName)
            // EntityMapper (not EntityBuilder) is required to retain the event payload -
            // see the matching comment in AuditingConfiguration.cs.
            .EntityMapper(ev => ChunkedAuditEventTableEntity.Create(ev.EventType ?? "unknown", Ulid.NewUlid().ToString(), ev)));

        return new ResilientAuditDataProvider(tableProvider, discordNotifier, logger);
    }

    extension(IServiceCollection services)
    {
        public void AddBackgroundJobs(IConfiguration configuration)
        {
            services.AddOptions<HangfireSettings>()
                .Bind(configuration.GetSection(HangfireSettings.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton(sp =>
            {
                var settings = sp.GetRequiredService<IOptions<HangfireSettings>>().Value;

                return settings;
            });

            // DashboardTriggerActorFilter reads the current request.
            services.AddHttpContextAccessor();
            services.AddHangfireInfrastructure(configuration);

            services.AddSingleton<ILoggerProvider, HangfireConsoleLoggerProvider>();

            string[] tags = ["infrastructure", "background-jobs"];

            services.AddHealthChecks()
                .AddHangfire(options => options.MinimumAvailableServers = 1,
                name: "Background Jobs",
                tags: tags);

            services.AddScoped<IBackgroundJobScheduler, HangfireBackgroundJobScheduler>();
            services.AddSingleton<IDomainEventPublisher, DomainEventPublisher>();
            services.AddScoped<IKeyedLockProvider, HangfireKeyedLockProvider>();
            services.AddSingleton<IJobAttempt, HangfireJobAttempt>();

            services.Scan(scan => scan
                .FromAssemblies(typeof(BackgroundJobsConfiguration).Assembly)
                .AddClasses(classes => classes
                    .AssignableTo(typeof(IBackgroundJobHandler<>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime());

            services.Scan(scan => scan
                .FromAssemblies(typeof(BackgroundJobsConfiguration).Assembly)
                .AddClasses(classes => classes
                    .AssignableTo(typeof(IDomainEventJob<>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime());
        }

        private void AddHangfireInfrastructure(IConfiguration configuration)
        {
            services.AddHangfire((serviceProvider, options) =>
            {
                HangfireSettings settings = serviceProvider.GetRequiredService<HangfireSettings>();
                var dataSource = serviceProvider.GetRequiredService<NpgsqlDataSource>();

                // Hangfire registers its own AutomaticRetryAttribute (10 attempts) by default. Before
                // OptOutAutomaticRetryAttribute, our AutomaticRetryAttribute replaced it because Hangfire keeps one
                // filter per type. The wrapper is a different type, so the default must go or it would still retry
                // jobs marked [NoAutomaticRetry]. Removing is idempotent; UseFilter below is just as process-wide.
                GlobalJobFilters.Filters.Remove<AutomaticRetryAttribute>();

                options
                    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                    .UseSimpleAssemblyNameTypeSerializer()
                    .UseRecommendedSerializerSettings()
                    .UseFilter(new OptOutAutomaticRetryAttribute(new AutomaticRetryAttribute { Attempts = settings.AutomaticRetryAttempts }))
                    .UseFilter(new HangfireJobExpirationFilterAttribute(settings))
                    .UseFilter(new HangfireConsoleServerFilter())
                    .UseFilter(new DiscordJobFailureFilter(serviceProvider.GetRequiredService<IDiscordNotifier>()))
                    .UseFilter(new CorrelationIdJobFilter())
                    // Before the audit filter, so the job's own audit event carries the dashboard user.
                    .UseFilter(new DashboardTriggerActorFilter(serviceProvider.GetRequiredService<IHttpContextAccessor>()))
                    .UseConsole()
                    .AddAuditJobExecutionFilter(config => config
                        .EventType("Job:{type}.{method}")
                        .ExcludeArguments()
                        // AuditJobExecutionFilterAttribute stashes its IAuditScope in PerformContext.Items
                        // under fixed string keys (not per-instance keys). If a job's method/type already
                        // carries its own [AuditJobExecutionFilter] attribute, that instance and this global
                        // one would both run OnPerforming/OnPerformed for the same job, clobbering each
                        // other's Items entry - whichever OnPerformed runs second finds its scope already
                        // removed and returns early, leaving its own audit event stuck unfinalized. Skip
                        // globally auditing any job that already opted in explicitly via its own attribute.
                        .AuditWhen(context =>
                            context.BackgroundJob.Job.Method.GetCustomAttribute<AuditJobExecutionFilterAttribute>() is null
                            && context.BackgroundJob.Job.Method.DeclaringType?.GetCustomAttribute<AuditJobExecutionFilterAttribute>() is null)
                        .DataProvider(CreateJobAuditDataProvider(
                            configuration.GetConnectionString("tables"),
                            serviceProvider.GetRequiredService<IDiscordNotifier>(),
                            serviceProvider.GetRequiredService<ILogger<ResilientAuditDataProvider>>())))
                    .UsePostgreSqlStorage(postgres => postgres
                        .UseConnectionFactory(new HangfireConnectionFactory(dataSource)),
                        new PostgreSqlStorageOptions
                        {
                            SchemaName = "hangfire",
                            PrepareSchemaIfNecessary = true,
                            // Explicit override of the library default (true). No job in this app relies on
                            // enlisting Hangfire's own storage writes into an ambient System.Transactions
                            // scope shared with application code - nothing here ever opens a TransactionScope.
                            // Leaving it enabled with no consumer is a pure liability: if the Postgres
                            // connection is lost while an ambient transaction is open (a server restart or
                            // failover), Npgsql can get stuck in an unrecoverable single-phase-rollback retry
                            // loop that never gives up, permanently consuming a Hangfire worker. See CLAUDE.md
                            // Learnings - "Hangfire PostgreSql EnableTransactionScopeEnlistment" for the
                            // incident this was found from.
                            EnableTransactionScopeEnlistment = false,
                            DeleteExpiredBatchSize = 1000,
                            QueuePollInterval = TimeSpan.FromSeconds(30),
                            JobExpirationCheckInterval = TimeSpan.FromHours(1),
                            CountersAggregateInterval = TimeSpan.FromMinutes(5),
                            TransactionSynchronisationTimeout = TimeSpan.FromSeconds(60)
                        })
                    .UseJobsInsights();
            });

            services.AddHangfireServer((serviceProvider, options) =>
            {
                HangfireSettings settings = serviceProvider.GetRequiredService<HangfireSettings>();

                options.WorkerCount = settings.WorkerCount;
                options.ServerName = $"API - {Environment.MachineName}";
                options.Queues = ["default"];
            });
        }
    }

    extension(WebApplication app)
    {
        public void UseBackgroundJobsDashboard()
        {
            // Only register the dashboard if Hangfire has been configured
            // This allows test to remove Hangfire services without breaking middleware
            if (app.Services.GetService(typeof(JobStorage)) is not null)
            {
                var websiteSettings = app.Services.GetService<WebsiteSettings>();

                app.UseHangfireDashboard(DashboardPath, new DashboardOptions
                {
                    // "Back to site" link: point at the website, not the API. Tests that remove
                    // security services leave this unset, which keeps Hangfire's default ("/").
                    AppPath = websiteSettings?.BaseUrl,
                    Authorization = [new HangfireApiDashboardAuthorizationFilter()],
                    DashboardTitle = "Background Jobs - API",
                    StatsPollingInterval = 5000,
                    DisplayStorageConnectionString = false,
                    // Viewing needs ViewDashboard (the Authorization filter); triggering, requeueing and deleting need TriggerJobs.
                    IsReadOnlyFunc = context => !HangfireApiDashboardAuthorizationFilter.CanTrigger(context.GetHttpContext().User)
                });
            }
        }
    }
}