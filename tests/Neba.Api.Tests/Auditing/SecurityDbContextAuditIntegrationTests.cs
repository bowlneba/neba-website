using Audit.Core;
using Audit.Core.Providers;
using Audit.EntityFramework;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

using Shouldly;

namespace Neba.Api.Tests.Auditing;

[IntegrationTest]
[Component("Auditing")]
[Collection("AuditConfigurationSequential")]
public sealed class SecurityDbContextAuditIntegrationTests(SecurityDbContextFixture securityDbContextFixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly PooledAuditSaveChangesInterceptor _auditInterceptor = new();

    private IAuditDataProvider _previousDataProvider = null!;
    private EventCreationPolicy _previousCreationPolicy;

    private InMemoryDataProvider _securityProvider = null!;
    private InMemoryDataProvider _defaultProvider = null!;

    public async ValueTask InitializeAsync()
    {
        _previousDataProvider = Audit.Core.Configuration.DataProvider;
        _previousCreationPolicy = Audit.Core.Configuration.CreationPolicy;

        await securityDbContextFixture.ResetAsync();

        _securityProvider = new InMemoryDataProvider();
        _defaultProvider = new InMemoryDataProvider();

        Audit.Core.Configuration.Setup()
            .Use(new SecurityAuditDataProviderRouter(_securityProvider, _defaultProvider))
            .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);
        Audit.Core.Configuration.ResetCustomActions();

        var enrichmentAction = new AuditEnrichmentAction(new HttpContextAccessor(), NullLogger<AuditEnrichmentAction>.Instance);
        Audit.Core.Configuration.AddCustomAction(ActionType.OnEventSaving, enrichmentAction.OnEventSaving);

        AuditingConfiguration.ConfigureSecurityDbContextAuditing();
    }

    public ValueTask DisposeAsync()
    {
        Audit.Core.Configuration.ResetCustomActions();
        Audit.Core.Configuration.DataProvider = _previousDataProvider;
        Audit.Core.Configuration.CreationPolicy = _previousCreationPolicy;

        return ValueTask.CompletedTask;
    }

    [Fact(DisplayName = "Saving an ApplicationUser through the real EF pipeline routes the audit event to the security provider")]
    public async Task SaveChanges_ShouldRouteToSecurityProvider_WhenTemplatedEventTypeRendersForSecurityDbContext()
    {
        // Arrange
        await using var dbContext = securityDbContextFixture.CreateDbContext(_auditInterceptor);
        var user = new ApplicationUser { UserName = "pat", Email = "pat@example.com" };
        await dbContext.Users.AddAsync(user, TestContext.Current.CancellationToken);

        // Act
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        var securityEvent = _securityProvider.GetAllEvents().ShouldHaveSingleItem();
        securityEvent.EventType.ShouldBe("EF:SecurityDbContext");
        _defaultProvider.GetAllEvents().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Saving an ApplicationUser through the real EF pipeline scrubs PII before it reaches the audit store")]
    public async Task SaveChanges_ShouldScrubPii_WhenApplicationUserIsSaved()
    {
        // Arrange
        const string email = "pat@example.com";

        await using var dbContext = securityDbContextFixture.CreateDbContext(_auditInterceptor);
        var user = new ApplicationUser { UserName = "pat", Email = email, PasswordHash = "super-secret-hash" };
        await dbContext.Users.AddAsync(user, TestContext.Current.CancellationToken);

        // Act
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = _securityProvider.GetAllEvents().ShouldHaveSingleItem().ShouldBeOfType<AuditEventEntityFramework>();
        var entry = auditEvent.EntityFrameworkEvent.Entries.ShouldHaveSingleItem();

        entry.ColumnValues["password_hash"].ShouldBe("[redacted]");
        entry.ColumnValues["email"].ShouldBe("p" + new string('*', email.Length - 1));
        entry.Entity.ShouldBeNull();
        auditEvent.ToJson().ShouldNotContain("super-secret-hash");
    }

    [Theory(DisplayName = "Security audit writes should never hold a raw email, hash or stamp")]
    [InlineData("Insert", TestDisplayName = "Insert")]
    [InlineData("Update", TestDisplayName = "Update")]
    [InlineData("Delete", TestDisplayName = "Delete")]
    public async Task SaveChanges_ShouldNeverRecordRawSecrets_WhenUserChanges(string action)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = ApplicationUserFactory.Create(userName: "pat@example.com", email: "pat@example.com");
        user.NormalizedEmail = "PAT@EXAMPLE.COM";
        user.NormalizedUserName = "PAT@EXAMPLE.COM";
        user.PasswordHash = "old-secret-hash";
        user.SecurityStamp = "old-secret-stamp";
        var writes = RecordWrites();
        await using var dbContext = securityDbContextFixture.CreateDbContext(_auditInterceptor);
        dbContext.Users.Add(user);

        if (action != "Insert")
        {
            await dbContext.SaveChangesAsync(ct);
            writes.Clear();

            if (action == "Update")
            {
                user.PasswordHash = "new-secret-hash";
                user.SecurityStamp = "new-secret-stamp";
                user.Email = "sam@example.com";
            }
            else
            {
                dbContext.Users.Remove(user);
            }
        }

        // Act
        await dbContext.SaveChangesAsync(ct);

        // Assert
        writes.ShouldNotBeEmpty();
        writes.ShouldAllBe(json => !json.Contains("secret", StringComparison.Ordinal)
            && !json.Contains("pat@example.com", StringComparison.OrdinalIgnoreCase)
            && !json.Contains("sam@example.com", StringComparison.OrdinalIgnoreCase));
        writes[^1].ShouldContain("password_hash");
        writes[^1].ShouldContain(action);
    }

    private static List<string> RecordWrites()
    {
        var writes = new List<string>();

        Audit.Core.Configuration.Setup()
            .UseDynamicProvider(provider => provider
                .OnInsert(auditEvent =>
                {
                    writes.Add(auditEvent.ToJson());

                    return Ulid.NewUlid();
                })
                .OnReplace((_, auditEvent) => writes.Add(auditEvent.ToJson())))
            .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);

        return writes;
    }
}