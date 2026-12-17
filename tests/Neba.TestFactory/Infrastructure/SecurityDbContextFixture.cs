using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Database;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Security;

using Respawn;
using Respawn.Graph;

namespace Neba.TestFactory.Infrastructure;

public sealed class SecurityDbContextFixture : IAsyncLifetime
{
    private static readonly PostgreSqlTemplate Template = new("security_template", MigrateTemplateAsync);

    private readonly PostgreSqlFixture _postgres = new(Template);
    private Respawner _respawner = null!;
    private ServiceProvider _serviceProvider = null!;

    public string ConnectionString => _postgres.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        await _postgres.InitializeAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTestAuthenticatorSecrets();
        services.AddDbContext<SecurityDbContext>(options =>
            options
                .UseNpgsql(_postgres.ConnectionString, npgsql => npgsql
                    .MigrationsHistoryTable(
                        SecurityDbContext.MigrationsHistoryTableName,
                        SecurityDbContext.Schema))
                .UseSnakeCaseNamingConvention());

        services
            .AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<SecurityDbContext>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<InviteTokenProvider>(InviteTokenProvider.ProviderName)
            .AddTokenProvider<ResetTokenProvider>(ResetTokenProvider.ProviderName)
            .AddTwoFactorSignIn();

        services.Configure<InviteTokenProviderOptions>(o => o.Name = InviteTokenProvider.ProviderName);
        services.Configure<ResetTokenProviderOptions>(o => o.Name = ResetTokenProvider.ProviderName);

        _serviceProvider = services.BuildServiceProvider();

        await using var connection = await _postgres.OpenConnectionAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = [SecurityDbContext.Schema],
            TablesToIgnore = [new Table(SecurityDbContext.Schema, SecurityDbContext.MigrationsHistoryTableName)]
        });
    }

    private static async Task MigrateTemplateAsync(string connectionString)
    {
        await using var context = new SecurityDbContext(new DbContextOptionsBuilder<SecurityDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable(SecurityDbContext.MigrationsHistoryTableName, SecurityDbContext.Schema))
            .UseSnakeCaseNamingConvention()
            .Options);

        await context.Database.MigrateAsync();
    }

    public async Task ResetAsync()
    {
        await using var connection = await _postgres.OpenConnectionAsync();
        await _respawner.ResetAsync(connection);
    }

    public IServiceScope CreateScope() => _serviceProvider.CreateScope();

    internal SecurityDbContext CreateDbContext(params IReadOnlyList<IInterceptor> extraInterceptors)
    {
        var options = new DbContextOptionsBuilder<SecurityDbContext>()
            .UseNpgsql(_postgres.ConnectionString, npgsql => npgsql
                .MigrationsHistoryTable(SecurityDbContext.MigrationsHistoryTableName, SecurityDbContext.Schema))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(extraInterceptors)
            .Options;

        return new SecurityDbContext(options);
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}