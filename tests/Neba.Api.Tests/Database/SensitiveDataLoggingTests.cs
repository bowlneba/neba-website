using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database;

[IntegrationTest]
[Component("Encryption")]
public sealed class SensitiveDataLoggingTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string Digits = "923456789";

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "With sensitive logging off, EF's logs for an SSN write should hold no ciphertext or hash")]
    public async Task SsnWrite_ShouldLogNoSecret_WhenSensitiveLoggingIsOff()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create(legacyId: 100_001);
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<Bowler>().Add(bowler);
            await seed.SaveChangesAsync(ct);
        }

        using var provider = new FakeLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(logging => logging.AddProvider(provider).SetMinimumLevel(LogLevel.Debug));
        // As production builds it, minus pooling and interceptors, and without EnableSensitiveDataLogging.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.ConnectionString, npgsql => npgsql.MigrationsHistoryTable(AppDbContext.MigrationsHistoryTableName, AppDbContext.DefaultSchema))
            .UseSnakeCaseNamingConvention()
            .EnableDetailedErrors()
            .UseLoggerFactory(loggerFactory)
            .Options;
        await using var db = new AppDbContext(options);
        var value = new EncryptedValue<BowlerPii>(
            await TestBowlerPii.CreateEncryptor().EncryptAsync(Digits, ct), TestBowlerPii.Hash(Digits));

        // Act
        await new BowlerSsnStore(db, new RecordingBowlerSsnAuditLog()).UpsertAsync([(bowler.Id, value)], ct);

        // Assert
        var records = provider.Collector.GetSnapshot();
        records.ShouldContain(r => r.Message.Contains("bowler_ssns", StringComparison.Ordinal));   // EF did log the command
        SsnLeakAssertions.ShouldHoldNone(records, SsnLeakAssertions.SecretsFor(Digits, value.Value));
    }

    [Fact(DisplayName = "The production AppDbContext should turn on sensitive logging only in a Debug build")]
    public void ProductionOptions_ShouldEnableSensitiveLoggingOnlyInDebug()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:bowlneba"] = "Host=localhost;Database=unused;Username=unused"
        });
        builder.AddDatabase();
        // The options factory resolves every interceptor; these are their dependencies. Not verified as a complete list.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<PooledAuditSaveChangesInterceptor>();
        builder.Services.AddSingleton(new Mock<IDomainEventPublisher>(MockBehavior.Strict).Object);
        using var services = builder.Services.BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<DbContextOptions<AppDbContext>>();
        var enabled = options.FindExtension<CoreOptionsExtension>()!.IsSensitiveDataLoggingEnabled;

        // Assert
#if DEBUG
        enabled.ShouldBeTrue();
#else
        enabled.ShouldBeFalse();   // CI runs Release (ci.yml lines 139 and 150), so CI pins the production setting
#endif
    }
}