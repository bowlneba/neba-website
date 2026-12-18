using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.TaxReporting.GetTaxPay;
using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;
using Neba.Api.Features.TaxReporting.SetTaxPayAmount;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

using Npgsql;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
public sealed class TaxPayAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";
    private const string AmountPath = $"/tax-years/2026/pay/amounts/{BowlerId}";
    private const string AmountBody = $$$"""{"year":2026,"bowlerId":"{{{BowlerId}}}","pay":{"amount":100}}""";
    private const string CompletionPath = "/tax-years/2026/pay/completion";
    private const string CompletionBody = """{"year":2026,"completion":{"acknowledgeWarnings":false}}""";

    private readonly Dictionary<string, IReadOnlyCollection<Permissions>> _rolePermissions = [];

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

        var pay = new Mock<IQueryHandler<GetTaxPayQuery, TaxPayDto>>(MockBehavior.Strict);
        pay.Setup(h => h.HandleAsync(It.IsAny<GetTaxPayQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxPayDtoFactory.Create());
        var count = new Mock<IQueryHandler<GetTaxPayEntryCountQuery, TaxPayEntryCountDto>>(MockBehavior.Strict);
        count.Setup(h => h.HandleAsync(It.IsAny<GetTaxPayEntryCountQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxPayEntryCountDtoFactory.Create());
        var set = new Mock<Neba.Api.Messaging.ICommandHandler<SetTaxPayAmountCommand, SavedTaxPayAmountDto>>(MockBehavior.Strict);
        set.Setup(h => h.HandleAsync(It.IsAny<SetTaxPayAmountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<SavedTaxPayAmountDto>)new SavedTaxPayAmountDto(100m, 1, "a@example.com", DateTimeOffset.UnixEpoch, 1, false));
        var remove = new Mock<Neba.Api.Messaging.ICommandHandler<RemoveTaxPayAmountCommand, Deleted>>(MockBehavior.Strict);
        remove.Setup(h => h.HandleAsync(It.IsAny<RemoveTaxPayAmountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<Deleted>)Result.Deleted);
        var complete = new Mock<Neba.Api.Messaging.ICommandHandler<MarkTaxPayCompleteCommand, CompletedTaxPayDto>>(MockBehavior.Strict);
        complete.Setup(h => h.HandleAsync(It.IsAny<MarkTaxPayCompleteCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<CompletedTaxPayDto>)new CompletedTaxPayDto("a@example.com", DateTimeOffset.UnixEpoch));
        builder.Services.AddSingleton(pay.Object);
        builder.Services.AddSingleton(count.Object);
        builder.Services.AddSingleton(set.Object);
        builder.Services.AddSingleton(remove.Object);
        builder.Services.AddSingleton(complete.Object);

        Type[] endpoints =
        [
            typeof(GetTaxPayEndpoint), typeof(GetTaxPayEntryCountEndpoint), typeof(SetTaxPayAmountEndpoint),
            typeof(RemoveTaxPayAmountEndpoint), typeof(MarkTaxPayCompleteEndpoint)
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(GetTaxPayEndpoint).Assembly];
                options.Filter = endpoints.Contains;
            })
            .AddVersioning();

        builder.Services.AddFusionCache();
        builder.AddSecurity();

        // The recent-code gate also reads the stored session, which these tokens have no row for.
        builder.Services.RemoveAll<IStoredSessionReader>();
        builder.Services.AddSingleton<IStoredSessionReader>(new StubStoredSessionReader
        {
            Record = StoredRefreshTokenFactory.Create(
                authenticationMethods: AuthenticationMethods.TwoFactor,
                twoFactorCodeAcceptedAt: DateTimeOffset.UtcNow)
        });

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // Left false so FastEndpoints' process-wide validator options are not changed for other tests.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        using (var scope = _app.Services.CreateScope())
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

            foreach (var name in (string[])[Roles.Admin, Roles.Webmaster, Roles.Manager, Roles.TournamentDirector])
            {
                var claims = await roles.GetClaimsAsync((await roles.FindByNameAsync(name))!);
                _rolePermissions[name] = [.. claims.Select(claim => Permissions.FromValue(claim.Value))];
            }
        }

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

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? accessToken, string? body = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, MediaTypeNames.Application.Json);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private Task<HttpResponseMessage> WriteAsync(string route, string? accessToken)
        => route switch
        {
            "set" => SendAsync(HttpMethod.Put, AmountPath, accessToken, AmountBody),
            "remove" => SendAsync(HttpMethod.Delete, $"{AmountPath}?version=1", accessToken),
            _ => SendAsync(HttpMethod.Put, CompletionPath, accessToken, CompletionBody)
        };

    [Theory(DisplayName = "A pay read should need a token and Tax.ViewReadiness, and not be stored")]
    [InlineData("/tax-years/2026/pay", TestDisplayName = "Pay")]
    [InlineData("/tax-years/2026/pay/entry-count", TestDisplayName = "Entry count")]
    public async Task Get_ShouldNeedViewPermission(string path)
    {
        // Arrange
        var other = TestAccessTokenFactory.Create(permissions: [Permissions.EnterTaxPay]);
        var viewer = TestAccessTokenFactory.Create(permissions: [Permissions.ViewTaxReadiness]);

        // Act
        using var anonymous = await SendAsync(HttpMethod.Get, path, null);
        using var refused = await SendAsync(HttpMethod.Get, path, other);
        using var allowed = await SendAsync(HttpMethod.Get, path, viewer);

        // Assert
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        allowed.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    [Theory(DisplayName = "A pay write should need a token and Tax.EnterPay, without a two-factor code")]
    [InlineData("set", HttpStatusCode.OK, TestDisplayName = "Set")]
    [InlineData("remove", HttpStatusCode.NoContent, TestDisplayName = "Remove")]
    [InlineData("complete", HttpStatusCode.OK, TestDisplayName = "Mark complete")]
    public async Task Write_ShouldNeedEnterPay(string route, HttpStatusCode success)
    {
        // Arrange
        var viewer = TestAccessTokenFactory.Create(permissions: [Permissions.ViewTaxReadiness]);
        var filer = TestAccessTokenFactory.Create(permissions: [Permissions.FileTaxReturns]);
        var enterer = TestAccessTokenFactory.Create(permissions: [Permissions.EnterTaxPay]);

        // Act
        using var anonymous = await WriteAsync(route, null);
        using var viewing = await WriteAsync(route, viewer);
        using var filing = await WriteAsync(route, filer);
        using var allowed = await WriteAsync(route, enterer);

        // Assert
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        viewing.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        filing.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        allowed.StatusCode.ShouldBe(success);
        allowed.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    [Theory(DisplayName = "Only Admin, Webmaster and Manager should be able to enter pay")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager")]
    [InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director")]
    public async Task Write_ShouldFollowSeededRoles(string role, bool allowed)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(roles: [role], permissions: _rolePermissions[role]);

        // Act
        using var response = await WriteAsync("set", token);

        // Assert
        response.StatusCode.ShouldBe(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden);
    }
}
