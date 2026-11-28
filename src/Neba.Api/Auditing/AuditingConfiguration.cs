using Audit.AzureStorageTables.ConfigurationApi;
using Audit.AzureStorageTables.Providers;
using Audit.Core;
using Audit.EntityFramework;
using Audit.WebApi;

using Azure.Identity;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.HallOfFame.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.News.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Identity;
using Neba.Api.Security.Domain;
using Neba.Api.Uploads;

namespace Neba.Api.Auditing;

internal static class AuditingConfiguration
{
    private static readonly string[] ExcludedPathPrefixes =
    [
        "/health",
        "/scalar",
        "/background-jobs",
        "/debug"
    ];

    // Azure Table Storage rejects '/', '\', '#', and '?' in PartitionKey/RowKey. API audit
    // events' EventType is "Api:{Method}:{Path}" (e.g. "Api:POST:/legacy/ping"), which always
    // contains '/' - inserting it as-is fails with a 400 InvalidInput on every non-GET request,
    // against real Azure Table Storage and the local Azurite emulator alike. Only the storage
    // key needs sanitizing; the unsanitized EventType is kept everywhere else (logs, Discord
    // alerts, the "AuditEvent" JSON column) for readability.
    internal static string ToPartitionKey(string? eventType) =>
        string.IsNullOrEmpty(eventType)
            ? "unknown"
            : eventType.Replace('/', '_').Replace('\\', '_').Replace('#', '_').Replace('?', '_');

    /// <summary>
    /// Opts the <see cref="AppDbContext"/> entity types in. Separate from <see cref="AddAuditing"/> so tests
    /// can apply the real opt-in list without the Azure Table provider wiring.
    /// </summary>
    internal static void ConfigureAppDbContextAuditing()
    {
        Audit.EntityFramework.Configuration.Setup()
            .ForContext<AppDbContext>(auditConfig => auditConfig
                .AuditEventType("EF:{context}")
                // Must be true so AuditEnrichmentAction.Enrich can read entry.Entity to build
                // scrubbed ColumnValues; it clears entry.Entity afterward so the raw,
                // unscrubbed entity is never itself serialized into the audit event.
                .IncludeEntityObjects(true))
            .UseOptIn()
            .Include<Bowler>()
            // Name is an owned type (Bowler.Name, OwnsOne) - EF Core models it as its own entity
            // type even though it shares Bowler's table, and UseOptIn() opts in per entity type.
            // Without this, a change to just the name (with no other Bowler property touched)
            // produces no audit row at all.
            .Include<Name>()
            .Include<BowlerMembership>()
            .Include<Season>()
            .Include<Tournament>()
            .Include<Series>()
            .Include<SeriesStage>()
            .Include<StageOverride>()
            .Include<PointsListOverride>()
            .Include<SeriesPosition>()
            .Include<SeriesPrize>()
            .Include<SeriesPayout>()
            .Include<OilPattern>()
            .Include<HallOfFameInduction>()
            .Include<HighAverageAward>()
            .Include<HighBlockAward>()
            .Include<BowlerOfTheYearAward>()
            .Include<BowlingCenter>()
            .Include<Sponsor>()
            .Include<Article>()
            .Include<PendingUpload>()
            .Include<Squad>()
            .Include<SquadScore>()
            .Include<TournamentResult>();
    }

    /// <summary>
    /// Opts the <see cref="SecurityDbContext"/> entity types in. Audit.NET's EF configuration is static, so
    /// tests apply this on its own rather than also opting in every <see cref="AppDbContext"/> entity.
    /// </summary>
    internal static void ConfigureSecurityDbContextAuditing()
    {
        Audit.EntityFramework.Configuration.Setup()
            .ForContext<SecurityDbContext>(auditConfig => auditConfig
                .AuditEventType("EF:{context}")
                .IncludeEntityObjects(true))
            .UseOptIn()
            .Include<ApplicationUser>()
            .Include<IdentityUserRole<Ulid>>()
            .Include<IdentityUserClaim<Ulid>>();
    }

    extension(IAzureTableConnectionConfigurator config)
    {
        /// <summary>
        /// Configures the Azure Table connection from a value that is either a classic connection string
        /// (local Azurite emulator) or a bare service endpoint URI (real Azure Storage account, where Aspire's
        /// "tables" resource authenticates via managed identity/<see cref="DefaultAzureCredential"/> instead of an
        /// account key). <see cref="IAzureTableConnectionConfigurator.ConnectionString(string)"/> alone cannot parse
        /// the latter - it expects key=value segments, not a URI.
        /// </summary>
        internal IAzureTablesEntityConfigurator ConfigureConnection(string? connectionOrEndpoint)
        {
            return Uri.TryCreate(connectionOrEndpoint, UriKind.Absolute, out var endpoint)
                ? config.Endpoint(endpoint, new DefaultAzureCredential())
                : config.ConnectionString(connectionOrEndpoint);
        }
    }

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddAuditing()
        {
            builder.AddAzureTableServiceClient("tables");

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            // PooledAuditSaveChangesInterceptor, not Audit.EntityFramework's own
            // AuditSaveChangesInterceptor - see its file comment for why: that type's
            // per-save state isn't safe to share across a pooled DbContext (AddDbContextPool).
            builder.Services.AddSingleton<PooledAuditSaveChangesInterceptor>();
            builder.Services.AddSingleton<AuditEnrichmentAction>();
            builder.Services.AddSingleton<ApiAuditPayloadScrubbingAction>();

            var defaultProvider = new AzureTableDataProvider(config => config
                .ConfigureConnection(builder.Configuration.GetConnectionString("tables"))
                .TableName(_ => "EFAuditEvents")
                // EntityMapper (not EntityBuilder) is required to retain the event payload:
                // ChunkedAuditEventTableEntity serializes the full event to JSON in "AuditEvent"
                // columns (split, since Table Storage caps a string column at 32K characters).
                // EntityBuilder without a .Columns(...) call produces a TableEntity
                // with no properties at all, silently discarding the payload.
                .EntityMapper(ev => ChunkedAuditEventTableEntity.Create(ToPartitionKey(ev.EventType), Ulid.NewUlid().ToString(), ev)));

            var securityProvider = new AzureTableDataProvider(config => config
                .ConfigureConnection(builder.Configuration.GetConnectionString("tables"))
                .TableName(_ => "SecurityAuditEvents")
                .EntityMapper(ev => ChunkedAuditEventTableEntity.Create(ToPartitionKey(ev.EventType), Ulid.NewUlid().ToString(), ev)));

            Audit.Core.Configuration.Setup()
                .Use(new SecurityAuditDataProviderRouter(securityProvider, defaultProvider))
                .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);

            ConfigureAppDbContextAuditing();
            ConfigureSecurityDbContextAuditing();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication UseApiAuditMiddleware()
        {
            var enrichmentAction = app.Services.GetRequiredService<AuditEnrichmentAction>();
            Audit.Core.Configuration.AddCustomAction(ActionType.OnEventSaving, enrichmentAction.OnEventSaving);

            var apiScrubbingAction = app.Services.GetRequiredService<ApiAuditPayloadScrubbingAction>();
            Audit.Core.Configuration.AddCustomAction(ActionType.OnEventSaving, apiScrubbingAction.OnEventSaving);

            var providerLogger = app.Services.GetRequiredService<ILogger<ResilientAuditDataProvider>>();
            var discordNotifier = app.Services.GetRequiredService<IDiscordNotifier>();
            Audit.Core.Configuration.DataProvider = new ResilientAuditDataProvider(Audit.Core.Configuration.DataProvider, discordNotifier, providerLogger);

            app.Use(async (context, next) =>
            {
                context.Request.EnableBuffering();
                await next(context);
            });

            app.UseAuditMiddleware(config => config
                .WithEventType(context => $"Api:{context.Request.Method}:{context.Request.Path}")
                .FilterByRequest(request => !HttpMethods.IsGet(request.Method)
                    && !ExcludedPathPrefixes.Any(prefix => request.Path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase)))
                .IncludeRequestBody(true)
                .IncludeResponseBody(true));

            return app;
        }
    }
}