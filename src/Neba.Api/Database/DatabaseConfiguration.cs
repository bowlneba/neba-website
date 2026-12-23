using EntityFramework.Exceptions.PostgreSQL;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

using Neba.Api.Database.Interceptors;
using Neba.Api.Database.Options;

using Npgsql;

namespace Neba.Api.Database;

internal static class DatabaseConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddDatabase()
        {
            const string connectionStringName = "bowlneba";

            builder.AddAzureNpgsqlDataSource(connectionStringName, settings =>
            {
                // Ensure connection string has SSL for non-local PostgreSQL hosts.
                // Local development hosts are allowed to omit SSL.
                if (!(HasExplicitSslMode(settings.ConnectionString)
                    || IsLocalConnectionString(settings.ConnectionString)))
                {
                    settings.ConnectionString += ";Ssl Mode=Require";
                }
            });
            // AddDbContextPool with (IServiceProvider, DbContextOptionsBuilder) overload is required
            // to resolve DI services (the interceptor) — AddAzureNpgsqlDbContext's configureDbContextOptions
            // only provides DbContextOptionsBuilder with no IServiceProvider access.
            builder.Services.AddDbContextPool<AppDbContext>((sp, options) =>
            {
                var dataSource = sp.GetRequiredService<NpgsqlDataSource>();
                var slowQuery = sp.GetRequiredService<SlowQueryInterceptor>();
                var queryTag = sp.GetRequiredService<QueryTagEnrichmentInterceptor>();
                var domainEvents = sp.GetRequiredService<DomainEventDispatcherInterceptor>();
                var audit = sp.GetRequiredService<PooledAuditSaveChangesInterceptor>();
                var liveUpdates = sp.GetRequiredService<LiveUpdateInterceptor>();

                options
                    .UseNpgsql(dataSource, npgsqlOptions => npgsqlOptions
                        .MigrationsHistoryTable(AppDbContext.MigrationsHistoryTableName, AppDbContext.DefaultSchema)
                        .EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorCodesToAdd: null))
                    .UseSnakeCaseNamingConvention()
                    .EnableDetailedErrors();

                AddInterceptorsThenExceptionProcessor(options, slowQuery, queryTag, domainEvents, audit, liveUpdates);

#if DEBUG
                options.EnableSensitiveDataLogging();
#endif
            });

            builder.Services.Configure<SlowQueryOptions>(builder.Configuration.GetSection(SlowQueryOptions.SectionName));
            builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<SlowQueryOptions>>().Value);

            builder.Services.AddSingleton<SlowQueryInterceptor>();
            builder.Services.AddSingleton<QueryTagEnrichmentInterceptor>();
            builder.Services.AddSingleton<DomainEventDispatcherInterceptor>();
            builder.Services.AddSingleton<LiveUpdateInterceptor>();
            // AuditSaveChanges Interceptor is registered by AddAuditing()
            // which must run before this in AddInfrastructure
            return builder;
        }

        // The processor goes last: it throws from SaveChangesFailed, so anything registered after it
        // never learns that the save failed. AppDbContextFixture calls this too, so tests cover the order.
        internal static void AddInterceptorsThenExceptionProcessor(
            DbContextOptionsBuilder options,
            params IInterceptor[] interceptors)
            => options
                .AddInterceptors(interceptors)
                .UseExceptionProcessor();

        private static bool HasExplicitSslMode(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            try
            {
                var connectionStringBuilder = new NpgsqlConnectionStringBuilder(connectionString);
                return connectionStringBuilder.SslMode is not SslMode.Disable and not SslMode.Prefer;
            }
            catch (ArgumentException)
            {
                return connectionString.Contains("Ssl Mode=", StringComparison.OrdinalIgnoreCase);
            }
        }

        private static bool IsLocalConnectionString(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            try
            {
                var connectionStringBuilder = new NpgsqlConnectionStringBuilder(connectionString);
                return IsLocalHost(connectionStringBuilder.Host);
            }
            catch (ArgumentException)
            {
                return connectionString.Contains("localhost", StringComparison.OrdinalIgnoreCase)
                    || connectionString.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                    || connectionString.Contains("::1", StringComparison.OrdinalIgnoreCase)
                    || connectionString.Contains(".local", StringComparison.OrdinalIgnoreCase);
            }
        }

        private static bool IsLocalHost(string? host)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                return false;
            }

            var hosts = host.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return (hosts.Length != 0)
                && hosts.All(static value =>
                    value.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("::1", StringComparison.OrdinalIgnoreCase)
                    || value.EndsWith(".local", StringComparison.OrdinalIgnoreCase));
        }
    }
}