using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Neba.Api.Contracts.Security.Authorization;
using Neba.Api.Database;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Security;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class SecurityConfigurationTests(SecurityDbContextFixture fixture) : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static WebApplicationBuilder CreateBuilderWithValidJwtSettings()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = "https://bowlneba.com",
            ["JwtSettings:Audience"] = "https://bowlneba.com",
            ["JwtSettings:SigningKey"] = new string('a', 32),
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        return builder;
    }

    [Fact(DisplayName = "UseSecurityInfrastructure should return the same WebApplication instance")]
    public async Task UseSecurityInfrastructure_ShouldReturnSameApp()
    {
        // Arrange
        // UseSecurityInfrastructureAsync() seeds roles/permission claims via RoleManager on startup,
        // which requires AddSecurity()'s full Identity/SecurityDbContext registration against a real
        // Postgres connection - hence the Testcontainers-backed fixture rather than a bare builder.
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());
        builder.Services.AddFusionCache();
        builder.AddSecurity();
        var app = builder.Build();

        // Act
        var result = await app.UseSecurityInfrastructureAsync();

        // Assert
        result.ShouldBeSameAs(app);
    }

    [Fact(DisplayName = "AddSecurity should register SecurityDbContext")]
    public void AddSecurity_ShouldRegisterSecurityDbContext()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();

        // Act
        builder.AddSecurity();

        // Assert
        builder.Services.ShouldContain(sd => sd.ServiceType == typeof(SecurityDbContext));
    }

    [Fact(DisplayName = "AddSecurity should register the authorization policy and permission-based authorization services")]
    public void AddSecurity_ShouldRegisterAuthorizationServices()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();

        // Act
        builder.AddSecurity();

        // Assert
        builder.Services.ShouldContain(sd => sd.ServiceType == typeof(IAuthorizationPolicyProvider)
            && sd.ImplementationType == typeof(PermissionPolicyProvider));
        builder.Services.ShouldContain(sd => sd.ServiceType == typeof(IAuthorizationHandler)
            && sd.ImplementationType == typeof(PermissionAuthorizationHandler));
        builder.Services.ShouldContain(sd => sd.ServiceType == typeof(IAuthorizationHandler)
            && sd.ImplementationType == typeof(RecentTwoFactorCodeAuthorizationHandler));
        builder.Services.ShouldNotContain(sd => sd.ServiceType == typeof(IAuthorizationHandler)
            && sd.ImplementationType == typeof(MfaAuthorizationHandler));
        builder.Services.ShouldContain(sd => sd.ServiceType == typeof(IAuthorizationMiddlewareResultHandler)
            && sd.ImplementationType == typeof(RecentTwoFactorCodeAuthorizationResultHandler));
    }

    [Fact(DisplayName = "AddSecurity should register JwtSettings and IJwtTokenService")]
    public void AddSecurity_ShouldRegisterJwtSettingsAndTokenService()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();

        // Act
        builder.AddSecurity();

        // Assert
        builder.Services.ShouldContain(sd => sd.ServiceType == typeof(IJwtTokenService)
            && sd.ImplementationType == typeof(JwtTokenService));
    }

    [Fact(DisplayName = "AddSecurity should return the same WebApplicationBuilder instance")]
    public void AddSecurity_ShouldReturnSameBuilder()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();

        // Act
        var result = builder.AddSecurity();

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact(DisplayName = "AddSecurity should give reset tokens 1 hour, invite tokens 1 day and older links 1 day, each under its own provider name")]
    public void AddSecurity_ShouldConfigureTokenLifespans()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x;Username=y;Password=z").Build());
        builder.AddSecurity();
        var provider = builder.Services.BuildServiceProvider();

        // Act
        var legacyOptions = provider.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;
        var resetOptions = provider.GetRequiredService<IOptions<ResetTokenProviderOptions>>().Value;
        var inviteOptions = provider.GetRequiredService<IOptions<InviteTokenProviderOptions>>().Value;
        var identityOptions = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        // Assert
        legacyOptions.TokenLifespan.ShouldBe(TimeSpan.FromDays(1));
        resetOptions.TokenLifespan.ShouldBe(TimeSpan.FromHours(1));
        resetOptions.Name.ShouldBe(ResetTokenProvider.ProviderName);
        inviteOptions.TokenLifespan.ShouldBe(TimeSpan.FromDays(1));
        inviteOptions.Name.ShouldBe(InviteTokenProvider.ProviderName);
        inviteOptions.Name.ShouldNotBe(resetOptions.Name);
        identityOptions.Tokens.ProviderMap.ShouldContainKey(InviteTokenProvider.ProviderName);
        identityOptions.Tokens.ProviderMap.ShouldContainKey(ResetTokenProvider.ProviderName);
    }

    [Fact(DisplayName = "AddSecurity should configure identity password and lockout options")]
    public void AddSecurity_ShouldConfigureIdentityOptions()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x;Username=y;Password=z").Build());
        builder.AddSecurity();
        var provider = builder.Services.BuildServiceProvider();

        // Act
        var identityOptions = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        // Assert
        identityOptions.Password.RequireDigit.ShouldBeTrue();
        identityOptions.Password.RequiredLength.ShouldBe(8);
        identityOptions.Password.RequireNonAlphanumeric.ShouldBeFalse();
        identityOptions.SignIn.RequireConfirmedEmail.ShouldBeTrue();
        identityOptions.User.RequireUniqueEmail.ShouldBeTrue();
        identityOptions.Lockout.AllowedForNewUsers.ShouldBeTrue();
        identityOptions.Lockout.MaxFailedAccessAttempts.ShouldBe(5);
        identityOptions.Lockout.DefaultLockoutTimeSpan.ShouldBe(TimeSpan.FromMinutes(5));
    }

    [Fact(DisplayName = "AddSecurity should configure the combined JWT-or-cookie scheme as the default authenticate scheme, JWT bearer as the default challenge scheme, with matching token validation parameters")]
    public void AddSecurity_ShouldConfigureJwtBearerAuthentication()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x;Username=y;Password=z").Build());
        builder.AddSecurity();
        var provider = builder.Services.BuildServiceProvider();

        // Act
        var authenticationOptions = provider.GetRequiredService<IOptions<AuthenticationOptions>>().Value;
        var jwtBearerOptions = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        // Assert
        // "JwtOrCookie" mirrors SecurityConfiguration's private CombinedAuthenticationScheme constant —
        // lets Hangfire's dashboard filter authenticate via either a bearer token or the website's auth cookie.
        authenticationOptions.DefaultAuthenticateScheme.ShouldBe("JwtOrCookie");
        authenticationOptions.DefaultChallengeScheme.ShouldBe(JwtBearerDefaults.AuthenticationScheme);
        jwtBearerOptions.TokenValidationParameters.ValidIssuer.ShouldBe("https://bowlneba.com");
        jwtBearerOptions.TokenValidationParameters.ValidAudience.ShouldBe("https://bowlneba.com");
        jwtBearerOptions.TokenValidationParameters.ValidateIssuerSigningKey.ShouldBeTrue();
    }

    [Fact(DisplayName = "AddSecurity should register the Authenticated authorization policy requiring an authenticated user")]
    public async Task AddSecurity_ShouldRegisterAuthenticatedPolicy()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x;Username=y;Password=z").Build());
        builder.AddSecurity();
        var provider = builder.Services.BuildServiceProvider();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        // Act
        var policy = await policyProvider.GetPolicyAsync(SecurityConfiguration.AuthenticatedPolicy);

        // Assert
        policy.ShouldNotBeNull();
        policy.Requirements.ShouldContain(r => r is DenyAnonymousAuthorizationRequirement);
    }

    [Fact(DisplayName = "AddSecurity should configure SecurityDbContext to use the registered NpgsqlDataSource")]
    public void AddSecurity_ShouldConfigureSecurityDbContextOptions()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x;Username=y;Password=z").Build());
        builder.AddSecurity();
        var provider = builder.Services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<DbContextOptions<SecurityDbContext>>();

        // Assert
        options.Extensions.ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "AddSecurity should register WebsiteSettings with the configured BaseUrl")]
    public void AddSecurity_ShouldRegisterWebsiteSettingsWithConfiguredBaseUrl()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x;Username=y;Pwd=z").Build());

        // Act
        builder.AddSecurity();
        var provider = builder.Services.BuildServiceProvider();
        var websiteSettings = provider.GetRequiredService<WebsiteSettings>();

        // Assert
        websiteSettings.BaseUrl.ShouldBe("https://bowlneba.com");
    }

    [Fact(DisplayName = "AddSecurity should throw when the JwtSettings configuration section is missing")]
    public void AddSecurity_ShouldThrow_WhenJwtSettingsSectionIsMissing()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();

        // Act
        WebApplicationBuilder Act() => builder.AddSecurity();

        // Assert
        Should.Throw<InvalidOperationException>((Func<WebApplicationBuilder>)Act)
            .Message.ShouldContain("JwtSettings");
    }

    [Fact(DisplayName = "AddSecurity should throw when JwtSettings SigningKey is empty")]
    public void AddSecurity_ShouldThrow_WhenSigningKeyIsEmpty()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = "https://bowlneba.com",
            ["JwtSettings:Audience"] = "https://bowlneba.com",
            ["JwtSettings:SigningKey"] = string.Empty,
        });

        // Act
        WebApplicationBuilder Act() => builder.AddSecurity();

        // Assert
        Should.Throw<InvalidOperationException>((Func<WebApplicationBuilder>)Act)
            .Message.ShouldContain("SigningKey must not be empty");
    }

    [Fact(DisplayName = "AddSecurity should throw when JwtSettings SigningKey is shorter than 32 bytes")]
    public void AddSecurity_ShouldThrow_WhenSigningKeyIsTooShort()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = "https://bowlneba.com",
            ["JwtSettings:Audience"] = "https://bowlneba.com",
            ["JwtSettings:SigningKey"] = new string('a', 16),
        });

        // Act
        WebApplicationBuilder Act() => builder.AddSecurity();

        // Assert
        Should.Throw<InvalidOperationException>((Func<WebApplicationBuilder>)Act)
            .Message.ShouldContain("at least 32 bytes");
    }

    [Fact(DisplayName = "AddSecurity should register the encrypted user store and both two-factor token providers, with a five-minute challenge")]
    public void AddSecurity_ShouldRegisterTwoFactorSignIn()
    {
        // Arrange
        var builder = CreateBuilderWithValidJwtSettings();
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder("Host=localhost;Database=x").Build());

        // Act
        builder.AddSecurity();

        // Assert
        var provider = builder.Services.BuildServiceProvider();
        var tokens = provider.GetRequiredService<IOptions<IdentityOptions>>().Value.Tokens;
        builder.Services.Last(sd => sd.ServiceType == typeof(IUserStore<ApplicationUser>))
            .ImplementationType.ShouldBe(typeof(EncryptedTwoFactorUserStore));
        tokens.ProviderMap[TokenOptions.DefaultAuthenticatorProvider].ProviderType
            .ShouldBe(typeof(SingleUseAuthenticatorTokenProvider));
        tokens.ProviderMap[SignInChallengeTokenProvider.ProviderName].ProviderType
            .ShouldBe(typeof(SignInChallengeTokenProvider));
        var challenge = provider.GetRequiredService<IOptions<SignInChallengeTokenProviderOptions>>().Value;
        challenge.TokenLifespan.ShouldBe(TimeSpan.FromMinutes(5));
        challenge.Name.ShouldBe(SignInChallengeTokenProvider.ProviderName);
    }
}