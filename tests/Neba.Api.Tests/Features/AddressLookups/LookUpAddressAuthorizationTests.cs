using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Features.AddressLookups;

[IntegrationTest]
[Component("AddressLookups")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class LookUpAddressAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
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

        var lookUp = new Mock<IQueryHandler<LookUpAddressQuery, ErrorOr<AddressLookupDto>>>(MockBehavior.Strict);
        lookUp.Setup(h => h.HandleAsync(It.IsAny<LookUpAddressQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AddressLookupDtoFactory.Create());
        builder.Services.AddSingleton(lookUp.Object);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(LookUpAddressEndpoint).Assembly];
                options.Filter = type => type == typeof(LookUpAddressEndpoint);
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

    private async Task<HttpResponseMessage> PostAsync(string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/address-lookups")
        {
            Content = JsonContent.Create(LookUpAddressRequestFactory.Create())
        };

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A lookup should need a token")]
    public async Task Post_ShouldReturn401_WithoutAToken()
    {
        // Arrange

        // Act
        using var response = await PostAsync(accessToken: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "A lookup should refuse a caller who may only view")]
    public async Task Post_ShouldReturn403_WithOnlyViewPermissions()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [Permissions.ViewBowlerAddresses, Permissions.ViewBowlingCenters]);

        // Act
        using var response = await PostAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A lookup should succeed with either verify permission and not be stored")]
    [InlineData("Bowlers.VerifyAddresses", TestDisplayName = "Bowlers")]
    [InlineData("BowlingCenters.VerifyAddress", TestDisplayName = "Bowling centers")]
    public async Task Post_ShouldReturn200AndNoStore_WithAVerifyPermission(string permissionValue)
    {
        // Arrange
        var permission = Permissions.AddressLookupPermissions.Single(p => p.Value == permissionValue);
        var token = TestAccessTokenFactory.Create(permissions: [permission]);

        // Act
        using var response = await PostAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}
