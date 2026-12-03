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

using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

using Refit;

namespace Neba.Api.Tests.Features.Bowlers;

[IntegrationTest]
[Component("Bowlers")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class BowlerAddressWriteAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";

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

        var save = new Mock<Messaging.ICommandHandler<SaveBowlerAddressCommand, Updated>>(MockBehavior.Strict);
        save.Setup(h => h.HandleAsync(It.IsAny<SaveBowlerAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        var resend = new Mock<Messaging.ICommandHandler<ResendBowlerAddressCommand, Success>>(MockBehavior.Strict);
        resend.Setup(h => h.HandleAsync(It.IsAny<ResendBowlerAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        builder.Services.AddSingleton(save.Object);
        builder.Services.AddSingleton(resend.Object);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(SaveBowlerAddressEndpoint).Assembly];
                options.Filter = type => type == typeof(SaveBowlerAddressEndpoint)
                    || type == typeof(ResendBowlerAddressEndpoint);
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

    // Sent through the website's own Refit client, so the resend call goes out exactly as the page will send it.
    private IBowlersApi Client(IReadOnlyCollection<Permissions>? permissions)
    {
        _client.DefaultRequestHeaders.Authorization = permissions is null
            ? null
            : new AuthenticationHeaderValue("Bearer", TestAccessTokenFactory.Create(permissions: permissions));

        return RestService.ForGenerated<IBowlersApi>(_client, ClientSettings);
    }

    private async Task<IApiResponse> SendAsync(string call, IReadOnlyCollection<Permissions>? permissions)
    {
        var api = Client(permissions);
        var ct = TestContext.Current.CancellationToken;

        return call == "save"
            ? await api.SaveBowlerAddressAsync(BowlerId, SaveBowlerAddressRequestFactory.Create(), ct)
            : await api.ResendBowlerAddressAsync(BowlerId, ct);
    }

    [Theory(DisplayName = "A bowler address write should need a token")]
    [InlineData("save", TestDisplayName = "Save")]
    [InlineData("resend", TestDisplayName = "Resend")]
    public async Task Write_ShouldReturn401_WithoutAToken(string call)
    {
        // Arrange

        // Act
        using var response = await SendAsync(call, permissions: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A bowler address write should refuse a caller who may only view, or verify centers")]
    [InlineData("save", TestDisplayName = "Save")]
    [InlineData("resend", TestDisplayName = "Resend")]
    public async Task Write_ShouldReturn403_WithoutTheVerifyPermission(string call)
    {
        // Arrange

        // Act
        using var response = await SendAsync(call, [Permissions.ViewBowlerAddresses, Permissions.VerifyBowlingCenterAddress]);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A bowler address write should succeed with the verify permission and not be stored")]
    [InlineData("save", HttpStatusCode.NoContent, TestDisplayName = "Save")]
    [InlineData("resend", HttpStatusCode.Accepted, TestDisplayName = "Resend, which has no body")]
    public async Task Write_ShouldSucceed_WithTheVerifyPermission(string call, HttpStatusCode expected)
    {
        // Arrange

        // Act
        using var response = await SendAsync(call, [Permissions.VerifyBowlerAddresses]);

        // Assert
        response.StatusCode.ShouldBe(expected);
        response.Headers!.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}
