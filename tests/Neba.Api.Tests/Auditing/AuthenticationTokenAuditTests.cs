using System.Diagnostics.CodeAnalysis;

using Audit.Core;
using Audit.Core.Providers;
using Audit.EntityFramework;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Auditing;
using Neba.Api.Database.Interceptors;
using Neba.Api.Security.Domain;
using Neba.Api.Tests.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Auditing;

// Audit.NET configuration is process-wide static state - see UserPermissionOverrideAuditIntegrationTests.
[IntegrationTest]
[Component("Security")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "The host is stopped, never disposed - see SecurityApiHost.StopAsync.")]
[Collection("AuditConfigurationSequential")]
public sealed class AuthenticationTokenAuditTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private InMemoryDataProvider _securityProvider = null!;
    private InMemoryDataProvider _defaultProvider = null!;
    private SecurityApiHost _host = null!;
    private IAuditDataProvider _previousProvider = null!;
    private EventCreationPolicy _previousPolicy;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        _securityProvider = new InMemoryDataProvider();
        _defaultProvider = new InMemoryDataProvider();

        _previousProvider = Audit.Core.Configuration.DataProvider;
        _previousPolicy = Audit.Core.Configuration.CreationPolicy;

        Audit.Core.Configuration.Setup()
            .Use(new SecurityAuditDataProviderRouter(_securityProvider, _defaultProvider))
            .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);
        Audit.Core.Configuration.ResetCustomActions();

        AuditingConfiguration.ConfigureSecurityDbContextAuditing();

        _host = await SecurityApiHost.StartAsync(fixture.ConnectionString, services =>
        {
            services.AddHttpContextAccessor();
            services.AddSingleton<PooledAuditSaveChangesInterceptor>();
        });
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _host.StopAsync();
        }
        finally
        {
            Audit.Core.Configuration.ResetCustomActions();
            Audit.Core.Configuration.DataProvider = _previousProvider;
            Audit.Core.Configuration.CreationPolicy = _previousPolicy;
        }
    }

    [Fact(DisplayName = "Saving an authenticator key or recovery codes writes no audit record of the stored token")]
    public async Task SavingTwoFactorData_ShouldNotAuditTheToken()
    {
        // Arrange
        using var scope = _host.App.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        _securityProvider.ClearEvents();

        // Act
        await userManager.ResetAuthenticatorKeyAsync(user);
        var key = (await userManager.GetAuthenticatorKeyAsync(user))!;
        var codes = (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))!.ToList();

        // Assert
        var events = _securityProvider.GetAllEvents().OfType<AuditEventEntityFramework>().ToList();

        // The user row is audited when its stamp changes, so the capture is known to work.
        events.ShouldNotBeEmpty();
        var entries = events.SelectMany(auditEvent => auditEvent.EntityFrameworkEvent.Entries).ToList();
        entries.ShouldAllBe(entry => !entry.ColumnValues.ContainsKey("login_provider"));
        var written = string.Concat(events.Select(auditEvent => auditEvent.ToJson()));
        written.ShouldNotContain(key);
        codes.ShouldAllBe(code => !written.Contains(code, StringComparison.Ordinal));
        _defaultProvider.GetAllEvents().ShouldBeEmpty();
    }
}