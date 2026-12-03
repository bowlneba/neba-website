using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Neba.Api.Contracts.Security;
using Neba.Api.ErrorHandling;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.ErrorHandling;

// The website keeps the body of a 4xx on the address routes only when it is application/problem+json, and reads the
// reason from it. These tests hold the API to that.
[IntegrationTest]
[Component("ErrorHandling")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class AddressProblemContentTypeTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string Reason = "A made-up reason for the test.";

    private static readonly Type[] HostedTypes =
    [
        typeof(SaveBowlerAddressEndpoint), typeof(SaveBowlerAddressRequestValidator),
        typeof(SaveBowlingCenterAddressEndpoint), typeof(SaveBowlingCenterAddressRequestValidator),
    ];

    private readonly Mock<NebaMessaging.ICommandHandler<SaveBowlerAddressCommand, Updated>> _bowlerHandler = new(MockBehavior.Strict);
    private readonly Mock<NebaMessaging.ICommandHandler<SaveBowlingCenterAddressCommand, Updated>> _centerHandler = new(MockBehavior.Strict);

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());
        builder.Services.AddSingleton(_bowlerHandler.Object);
        builder.Services.AddSingleton(_centerHandler.Object);
        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(SaveBowlerAddressEndpoint).Assembly];
                options.Filter = type => HostedTypes.Contains(type);
            })
            .AddVersioning();
        builder.Services.AddFusionCache();
        builder.AddSecurity();

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // The same settings as SeriesApiHost: the naming policies stay off because they are process-wide.
        _app.UseFastEndpoints(config =>
        {
            config.Serializer.Options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            config.Binding.UsePropertyNamingPolicy = false;
            config.Validation.UsePropertyNamingPolicy = false;
            config.Errors.ConfigureErrorHandling();
        });

        await _app.StartAsync();

        var address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.StopAsync();

        // Deliberately not disposing _app - see docs/learnings/testing.md.
    }

    private async Task<HttpResponseMessage> PutAsync<TBody>(string url, TBody body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri(url, UriKind.Relative))
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestAccessTokenFactory.Create(
            permissions: [Permissions.VerifyBowlerAddresses, Permissions.VerifyBowlingCenterAddress]));

        return await _client.SendAsync(request, ct);
    }

    private static async Task ShouldBeProblemWithReasonAsync(HttpResponseMessage response, HttpStatusCode status, CancellationToken ct)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadAsStringAsync(ct)).ShouldContain(Reason);
    }

    private static Error Refusal(HttpStatusCode status)
        => status == HttpStatusCode.Conflict
            ? Error.Conflict("Test.Conflict", Reason)
            : Error.Validation("Test.Validation", Reason);

    [Theory(DisplayName = "A refused bowler address save should be problem details that carry the reason")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task SaveBowlerAddress_ShouldReturnProblemJson_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _bowlerHandler
            .Setup(h => h.HandleAsync(It.IsAny<SaveBowlerAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Refusal(status));
        var body = SaveBowlerAddressRequestFactory.Create();

        // Act
        using var response = await PutAsync($"/bowlers/{body.BowlerId}/address", body, ct);

        // Assert
        await ShouldBeProblemWithReasonAsync(response, status, ct);
    }

    [Theory(DisplayName = "A refused center address save should be problem details that carry the reason")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task SaveBowlingCenterAddress_ShouldReturnProblemJson_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _centerHandler
            .Setup(h => h.HandleAsync(It.IsAny<SaveBowlingCenterAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Refusal(status));
        var body = SaveBowlingCenterAddressRequestFactory.Create();

        // Act
        using var response = await PutAsync($"/bowling-centers/{body.CertificationNumber}/address", body, ct);

        // Assert
        await ShouldBeProblemWithReasonAsync(response, status, ct);
    }
}
