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
using Neba.Api.Features.Tournaments.CreateSidePrizeFund;
using Neba.Api.Features.Tournaments.DeleteSidePrizeFund;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditSidePrizeFund;
using Neba.Api.Features.Tournaments.ListSidePrizeFunds;
using Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using Npgsql;

using NebaMessaging = Neba.Api.Messaging;
using SecurityRoles = Neba.Api.Security.Domain.Roles;

namespace Neba.Api.Tests.Features.Tournaments.SidePrizeFunds;

[IntegrationTest]
[Component("Tournaments")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
public sealed class SidePrizeFundEndpointsAuthorizationTests(SecurityDbContextFixture fixture)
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

        // AddSecurity() registers SecurityDbContext against a NpgsqlDataSource, and
        // UseSecurityInfrastructureAsync() seeds roles/permission claims via RoleManager on
        // startup - both require a real Postgres connection, hence the Testcontainers-backed fixture.
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());

        var listSidePrizeFunds = new Mock<NebaMessaging.IQueryHandler<ListSidePrizeFundsQuery, ErrorOr<SidePrizeFundsDto>>>(MockBehavior.Strict);
        listSidePrizeFunds
            .Setup(h => h.HandleAsync(It.IsAny<ListSidePrizeFundsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SidePrizeFundsDtoFactory.Create());
        builder.Services.AddSingleton(listSidePrizeFunds.Object);

        var createSidePrizeFund = new Mock<NebaMessaging.ICommandHandler<CreateSidePrizeFundCommand, SidePrizeFundId>>(MockBehavior.Strict);
        createSidePrizeFund
            .Setup(h => h.HandleAsync(It.IsAny<CreateSidePrizeFundCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SidePrizeFundId.New());
        builder.Services.AddSingleton(createSidePrizeFund.Object);

        var editSidePrizeFund = new Mock<NebaMessaging.ICommandHandler<EditSidePrizeFundCommand, Updated>>(MockBehavior.Strict);
        editSidePrizeFund
            .Setup(h => h.HandleAsync(It.IsAny<EditSidePrizeFundCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        builder.Services.AddSingleton(editSidePrizeFund.Object);

        var deleteSidePrizeFund = new Mock<NebaMessaging.ICommandHandler<DeleteSidePrizeFundCommand, Deleted>>(MockBehavior.Strict);
        deleteSidePrizeFund
            .Setup(h => h.HandleAsync(It.IsAny<DeleteSidePrizeFundCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Deleted);
        builder.Services.AddSingleton(deleteSidePrizeFund.Object);

        var saveWinners = new Mock<NebaMessaging.ICommandHandler<SaveSidePrizeFundWinnersCommand, Updated>>(MockBehavior.Strict);
        saveWinners
            .Setup(h => h.HandleAsync(It.IsAny<SaveSidePrizeFundWinnersCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        builder.Services.AddSingleton(saveWinners.Object);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListSidePrizeFundsEndpoint).Assembly];
                options.Filter = type => type.Name is
                    nameof(ListSidePrizeFundsEndpoint) or
                    nameof(CreateSidePrizeFundEndpoint) or
                    nameof(EditSidePrizeFundEndpoint) or
                    nameof(DeleteSidePrizeFundEndpoint) or
                    nameof(SaveSidePrizeFundWinnersEndpoint);
            })
            .AddVersioning();

        builder.Services.AddFusionCache();
        builder.AddSecurity();

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled
        // here: FastEndpoints' ValidatorOptions.Global mutation otherwise leaks into every other
        // validator test for the rest of the shared-process test run.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await _app.StartAsync();

        var address = _app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.StopAsync();

        // Deliberately not disposing _app: UseFastEndpoints() points FastEndpoints' process-wide
        // static service resolver at this host's IServiceProvider. Disposing it here would leave
        // that global resolver pointing at a disposed provider for the rest of the test run,
        // breaking every unrelated Factory.Create<TEndpoint>() call (unit tests in other classes)
        // that happens to execute afterward with an ObjectDisposedException.
    }

    private const string Base = "/tournaments/" + SidePrizeFundIds.ValidTournamentId + "/side-prize-funds";

    public static TheoryData<string, string, HttpStatusCode> Routes() => new()
    {
        { "GET", Base, HttpStatusCode.OK },
        { "POST", Base, HttpStatusCode.Created },
        { "PUT", Base + "/" + SidePrizeFundIds.ValidFundId, HttpStatusCode.NoContent },
        { "DELETE", Base + "/" + SidePrizeFundIds.ValidFundId, HttpStatusCode.NoContent },
        { "PUT", Base + "/" + SidePrizeFundIds.ValidFundId + "/winners", HttpStatusCode.NoContent }
    };

    private async Task<HttpResponseMessage> SendAsync(string method, string route, string? accessToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route);

        ArgumentNullException.ThrowIfNull(route);

        if (method == "POST")
        {
            request.Content = JsonContent.Create(CreateSidePrizeFundRequestFactory.Create());
        }
        else if (route.EndsWith("/winners", StringComparison.Ordinal))
        {
            request.Content = JsonContent.Create(SaveSidePrizeFundWinnersRequestFactory.Create());
        }
        else if (method == "PUT")
        {
            request.Content = JsonContent.Create(EditSidePrizeFundRequestFactory.Create());
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client.SendAsync(request, ct);
    }

    [Theory(DisplayName = "Each side prize fund route should return 401 without an access token")]
    [MemberData(nameof(Routes))]
    public async Task Send_ShouldReturn401_WhenNoAccessToken(string method, string route, HttpStatusCode success)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var response = await SendAsync(method, route, accessToken: null, ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, $"instead of {success}");
    }

    [Theory(DisplayName = "Each side prize fund route should return 403 without the Tournaments.ManageSideFunds permission")]
    [MemberData(nameof(Routes))]
    public async Task Send_ShouldReturn403_WhenTokenLacksPermission(string method, string route, HttpStatusCode success)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ManagePrizeList]);

        // Act
        using var response = await SendAsync(method, route, token, ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"instead of {success}");
    }

    [Theory(DisplayName = "Each side prize fund route should succeed, not to be stored, with the permission")]
    [MemberData(nameof(Routes))]
    public async Task Send_ShouldSucceed_WhenTokenHasPermission(string method, string route, HttpStatusCode success)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ManageSideFunds]);

        // Act
        using var response = await SendAsync(method, route, token, ct);

        // Assert
        response.StatusCode.ShouldBe(success);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
    }
}
