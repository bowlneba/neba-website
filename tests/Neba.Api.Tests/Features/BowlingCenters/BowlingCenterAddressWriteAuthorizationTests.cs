using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.Security;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;

using Npgsql;

using Refit;

namespace Neba.Api.Tests.Features.BowlingCenters;

[IntegrationTest]
[Component("BowlingCenters")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class BowlingCenterAddressWriteAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private static readonly RefitSettings ClientSettings = new()
    {
        ContentSerializer = new SystemTextJsonContentSerializer(
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() })
    };

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());

        var save = new Mock<Messaging.ICommandHandler<SaveBowlingCenterAddressCommand, Updated>>(MockBehavior.Strict);
        save.Setup(h => h.HandleAsync(It.IsAny<SaveBowlingCenterAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        builder.Services.AddSingleton(save.Object);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(SaveBowlingCenterAddressEndpoint).Assembly];
                options.Filter = type => type == typeof(SaveBowlingCenterAddressEndpoint);
            })
            .AddVersioning();

        builder.Services.AddFusionCache();
        builder.AddSecurity();

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // Left false so FastEndpoints' process-wide validator options are not changed for other tests.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await _app.StartAsync();

        var url = _app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        _client = new HttpClient { BaseAddress = new Uri(url) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();

        // Stopped, never disposed: FastEndpoints' static service resolver points at this host.
        await _app.StopAsync();
    }

    // Sent through the website's own Refit client interface.
    private IBowlingCentersApi Client(IReadOnlyCollection<Permissions>? permissions)
    {
        _client.DefaultRequestHeaders.Authorization = permissions is null
            ? null
            : new AuthenticationHeaderValue("Bearer", TestAccessTokenFactory.Create(permissions: permissions));

        return RestService.ForGenerated<IBowlingCentersApi>(_client, ClientSettings);
    }

    private async Task<IApiResponse> SaveAsync(IReadOnlyCollection<Permissions>? permissions)
        => await Client(permissions).SaveBowlingCenterAddressAsync(
            BowlingCenterFactory.ValidCertificationNumber,
            SaveBowlingCenterAddressRequestFactory.Create(),
            TestContext.Current.CancellationToken);

    [Fact(DisplayName = "A center address save should need a token")]
    public async Task Save_ShouldReturn401_WithoutAToken()
    {
        // Arrange

        // Act
        using var response = await SaveAsync(permissions: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "A center address save should refuse a caller who may only view, or verify bowlers")]
    public async Task Save_ShouldReturn403_WithoutTheVerifyPermission()
    {
        // Arrange

        // Act
        using var response = await SaveAsync([Permissions.ViewBowlingCenters, Permissions.VerifyBowlerAddresses]);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "A center address save should succeed with the verify permission and not be stored")]
    public async Task Save_ShouldSucceed_WithTheVerifyPermission()
    {
        // Arrange

        // Act
        using var response = await SaveAsync([Permissions.VerifyBowlingCenterAddress]);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers!.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}
