using Audit.AzureStorageTables.ConfigurationApi;
using Audit.AzureStorageTables.Providers;
using Audit.Core;
using Audit.EntityFramework;
using Audit.WebApi;

using Azure.Identity;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.HallOfFame.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.News.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.TaxReporting.Domain;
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

    // Read by the setup below and by the classification inventory test. Every owned type of an
    // audited entity must be listed: EF models each as its own entity type, and UseOptIn opts in
    // per type. Name, for one, shares Bowler's table, and without it a change to just the name
    // produces no audit row at all.
    //
    // Not listed, on purpose: BowlerSsn and its owned EncryptedValue<BowlerPii>. A change row would hold the
    // ciphertext and hash. BowlerSsnStore records its own event (Pii:BowlerSsnWritten) with no value instead.
    // AuditClassificationInventoryTests shows both as "not audited"; adding either here is a security change.
    internal static readonly IReadOnlyList<Type> AppDbContextAuditedTypes =
    [
        typeof(Bowler), typeof(Name), typeof(BowlerMembership), typeof(Season), typeof(Tournament),
        typeof(Series), typeof(SeriesFinale), typeof(SeriesStage), typeof(StageOverride),
        typeof(PointsListOverride), typeof(SeriesPosition), typeof(SeriesPrize), typeof(SeriesPayout),
        typeof(OilPattern), typeof(HallOfFameInduction), typeof(HighAverageAward),
        typeof(HighBlockAward), typeof(BowlerOfTheYearAward), typeof(BowlingCenter),
        typeof(LaneConfiguration), typeof(LaneRange), typeof(Sponsor), typeof(ContactInfo),
        typeof(PhoneNumber), typeof(EmailAddress), typeof(Article), typeof(ArticleAttachment),
        typeof(PendingUpload), typeof(Squad), typeof(SquadScore), typeof(Registration), typeof(TournamentResult),
        typeof(TaxReturn), typeof(TaxFiling), typeof(TaxPayAmount), typeof(TaxPayYear), typeof(FineTemplate),
        typeof(BowlerFine), typeof(TournamentFinalist), typeof(Match), typeof(MatchCompetitor), typeof(MatchGameScore),
        typeof(TournamentArtifact), typeof(TournamentPrizeList), typeof(TournamentSidePrize), typeof(TournamentLineage),
        typeof(SidePrizeFund), typeof(SidePrizeFundContribution), typeof(SidePrizeFundPlace), typeof(SidePrizeFundWinner),
        typeof(LineageFigures)
    ];

    internal static readonly IReadOnlyList<Type> SecurityDbContextAuditedTypes =
    [
        typeof(ApplicationUser), typeof(IdentityUserRole<Ulid>), typeof(IdentityUserClaim<Ulid>)
    ];

    /// <summary>
    /// Opts the <see cref="AppDbContext"/> entity types in. Separate from <see cref="AddAuditing"/> so tests
    /// can apply the real opt-in list without the Azure Table provider wiring.
    /// </summary>
    internal static void ConfigureAppDbContextAuditing()
    {
        var optIn = Audit.EntityFramework.Configuration.Setup()
            .ForContext<AppDbContext>(auditConfig => auditConfig
                .AuditEventType("EF:{context}")
                // Entity objects are never attached; AuditEnrichmentAction classifies each column
                // from EF's own model.
                .IncludeEntityObjects(false)
                .ExcludeValidationResults(true))
            .UseOptIn();

        foreach (var type in AppDbContextAuditedTypes)
        {
            optIn.Include(type);
        }
    }

    /// <summary>
    /// Opts the <see cref="SecurityDbContext"/> entity types in. Audit.NET's EF configuration is static, so
    /// tests apply this on its own rather than also opting in every <see cref="AppDbContext"/> entity.
    /// </summary>
    internal static void ConfigureSecurityDbContextAuditing()
    {
        var optIn = Audit.EntityFramework.Configuration.Setup()
            .ForContext<SecurityDbContext>(auditConfig => auditConfig
                .AuditEventType("EF:{context}")
                .IncludeEntityObjects(false)
                .ExcludeValidationResults(true))
            .UseOptIn();

        foreach (var type in SecurityDbContextAuditedTypes)
        {
            optIn.Include(type);
        }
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
            builder.Services.TryAddSingleton<IAuditScopeFactory, AuditScopeFactory>();
            builder.Services.AddSingleton<IBowlerSsnAuditLog, BowlerSsnAuditLog>();
            builder.Services.AddSingleton<ITaxFilingAuditLog, TaxFilingAuditLog>();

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