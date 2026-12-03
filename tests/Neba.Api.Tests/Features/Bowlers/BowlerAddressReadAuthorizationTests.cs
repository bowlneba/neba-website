using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Features.Bowlers;

[IntegrationTest]
[Component("Bowlers")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class BowlerAddressReadAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";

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

        var list = new Mock<IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>>>(MockBehavior.Strict);
        list.Setup(h => h.HandleAsync(It.IsAny<ListBowlerAddressesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BowlerAddressListItemDto>([], 0));
        var counts = new Mock<IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto>>(MockBehavior.Strict);
        counts.Setup(h => h.HandleAsync(It.IsAny<GetBowlerAddressCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BowlerAddressCountsDtoFactory.Create());
        var address = new Mock<IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>>>(MockBehavior.Strict);
        address.Setup(h => h.HandleAsync(It.IsAny<GetBowlerAddressQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BowlerAddressDtoFactory.Create());
        builder.Services.AddSingleton(list.Object);
        builder.Services.AddSingleton(counts.Object);
        builder.Services.AddSingleton(address.Object);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListBowlerAddressesEndpoint).Assembly];
                options.Filter = type => type == typeof(ListBowlerAddressesEndpoint)
                    || type == typeof(GetBowlerAddressCountsEndpoint)
                    || type == typeof(GetBowlerAddressEndpoint);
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

    private async Task<HttpResponseMessage> GetAsync(string path, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "A bowler address read should need a token")]
    [InlineData("/bowlers/addresses", TestDisplayName = "List")]
    [InlineData("/bowlers/addresses/counts", TestDisplayName = "Counts")]
    [InlineData($"/bowlers/{BowlerId}/address", TestDisplayName = "One bowler")]
    public async Task Get_ShouldReturn401_WithoutAToken(string path)
    {
        // Arrange

        // Act
        using var response = await GetAsync(path, accessToken: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A bowler address read should refuse the other module's permissions")]
    [InlineData("/bowlers/addresses", TestDisplayName = "List")]
    [InlineData("/bowlers/addresses/counts", TestDisplayName = "Counts")]
    [InlineData($"/bowlers/{BowlerId}/address", TestDisplayName = "One bowler")]
    public async Task Get_ShouldReturn403_WithoutTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A bowler address read should succeed with the view permission and not be stored")]
    [InlineData("/bowlers/addresses", TestDisplayName = "List")]
    [InlineData("/bowlers/addresses/counts", TestDisplayName = "Counts")]
    [InlineData($"/bowlers/{BowlerId}/address", TestDisplayName = "One bowler")]
    public async Task Get_ShouldReturn200AndNoStore_WithTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewBowlerAddresses]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}
