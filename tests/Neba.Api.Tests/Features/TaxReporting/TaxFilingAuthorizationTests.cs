using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.TaxReporting.DiscardTaxReturn;
using Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.GetFilingReview;
using Neba.Api.Features.TaxReporting.GetTaxFiling;
using Neba.Api.Features.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;
using Neba.Api.Features.TaxReporting.OrderMailedCopy;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.TaxReporting.SetScholarships;
using Neba.Api.Messaging;
using Neba.Api.Security;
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
[Collection<SecurityDbContextFixture>]
[SuppressMessage("Reliability", "CA2213", Justification = "The app is stopped, never disposed.")]
public sealed class TaxFilingAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string Returns = "/tax-years/2026/forms/1099-misc/returns";
    private const string Id = "01JZZZZZZZZZZZZZZZZZZZZZZZ";

    public static TheoryData<string, string, string?> Writes => new()
    {
        { "POST", Returns, """{"year":2026,"form":"1099-misc","preparation":{"overrideReasons":[]}}""" },
        { "POST", "/tax-years/2026/forms/1099-misc/transmissions", """{"year":2026,"form":"1099-misc","transmission":{"expectedCount":1}}""" },
        { "DELETE", "/tax-years/2026/forms/1099-misc/drafts", null },
        { "DELETE", $"/tax-returns/{Id}", null },
        { "POST", $"/tax-returns/{Id}/mailed-copy", null },
        { "PUT", $"/tax-returns/{Id}/correction", null },
    };

    public static TheoryData<string> Reads =>
    [
        Returns,
        $"{Returns}/counts",
        $"/tax-filings/{Id}",
    ];

    private readonly StubStoredSessionReader _sessions = new();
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

        Command<PrepareTaxReturnsCommand, PreparedFilingDto>(
            builder.Services, PreparedFilingDtoFactory.Create());
        Command<FileTaxReturnsCommand, QueuedFilingDto>(builder.Services, QueuedFilingDtoFactory.Create());
        Command<DiscardTaxReturnDraftsCommand, Deleted>(builder.Services, Result.Deleted);
        Command<DiscardTaxReturnCommand, Deleted>(builder.Services, Result.Deleted);
        Command<OrderMailedCopyCommand, MailOrderDto>(builder.Services, MailOrderDtoFactory.Create());
        Command<MarkTaxReturnCorrectedCommand, Updated>(builder.Services, Result.Updated);
        Command<SetScholarshipsCommand, Updated>(builder.Services, Result.Updated);
        Query<GetFilingReviewQuery, FilingReviewDto>(builder.Services, FilingReviewDtoFactory.Create());
        Query<GetTaxReturnCountsQuery, TaxReturnCountsDto>(builder.Services, TaxReturnCountsDtoFactory.Create());
        Query<GetTaxFilingQuery, ErrorOr<TaxFilingDto>>(builder.Services, TaxFilingDtoFactory.Create());

        Type[] endpoints =
        [
            typeof(GetFilingReviewEndpoint), typeof(GetTaxReturnCountsEndpoint), typeof(GetTaxFilingEndpoint),
            typeof(PrepareTaxReturnsEndpoint), typeof(FileTaxReturnsEndpoint), typeof(DiscardTaxReturnDraftsEndpoint),
            typeof(DiscardTaxReturnEndpoint), typeof(OrderMailedCopyEndpoint),
            typeof(MarkTaxReturnCorrectedEndpoint), typeof(SetScholarshipsEndpoint),
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(FileTaxReturnsEndpoint).Assembly];
                options.Filter = endpoints.Contains;
            })
            .AddVersioning();
        builder.Services.AddFusionCache();
        builder.AddSecurity();
        builder.Services.RemoveAll<IStoredSessionReader>();
        builder.Services.AddSingleton<IStoredSessionReader>(_sessions);

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // Left false so FastEndpoints' process-wide validator options are not changed for other tests.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);
        await _app.StartAsync();

        _client = new HttpClient
        {
            BaseAddress = new Uri(_app.Services.GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!.Addresses.First()),
        };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();

        // Stopped, never disposed: FastEndpoints' static service resolver points at this host.
        await _app.StopAsync();
    }

    private static void Command<TCommand, TResult>(IServiceCollection services, TResult result)
        where TCommand : Neba.Api.Messaging.ICommand<TResult>
    {
        var handler = new Mock<Neba.Api.Messaging.ICommandHandler<TCommand, TResult>>(MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<TCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<TResult>)result);
        services.AddSingleton(handler.Object);
    }

    private static void Query<TQuery, TResult>(IServiceCollection services, TResult result)
        where TQuery : Neba.Api.Messaging.IQuery<TResult>
    {
        var handler = new Mock<Neba.Api.Messaging.IQueryHandler<TQuery, TResult>>(MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<TQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);
        services.AddSingleton(handler.Object);
    }

    private static string Token(Permissions permission, DateTimeOffset? acceptedAt)
        => TestAccessTokenFactory.Create(
            permissions: [permission],
            authenticationMethods: acceptedAt is null ? null : AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: acceptedAt);

    private async Task<HttpStatusCode> SendAsync(string method, string path, string? body, string? token)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    private void StoreCode(DateTimeOffset? acceptedAt)
        => _sessions.Record = StoredRefreshTokenFactory.Create(
            authenticationMethods: acceptedAt is null ? null : AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: acceptedAt);

    [Theory(DisplayName = "A filing write should refuse an anonymous caller")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn401_WhenAnonymous(string method, string path, string? body)
    {
        // Arrange
        StoreCode(null);

        // Act
        var status = await SendAsync(method, path, body, token: null);

        // Assert
        status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A filing write should refuse a caller who can only view tax readiness")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn403_WithViewPermissionOnly(string method, string path, string? body)
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        StoreCode(now);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.ViewTaxReadiness, now));

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A filing write should refuse Tax.File without a two-factor code")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn403_WithoutTwoFactor(string method, string path, string? body)
    {
        // Arrange
        StoreCode(null);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.FileTaxReturns, null));

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A filing write should refuse a two-factor code older than 15 minutes")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn403_WithStaleCode(string method, string path, string? body)
    {
        // Arrange
        var old = DateTimeOffset.UtcNow.AddMinutes(-16);
        StoreCode(old);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.FileTaxReturns, old));

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A filing write should accept Tax.File with a recent code")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldSucceed_WithRecentCode(string method, string path, string? body)
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        StoreCode(now);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.FileTaxReturns, now));

        // Assert
        ((int)status).ShouldBeInRange(200, 299);
    }

    [Theory(DisplayName = "A filing read should need Tax.ViewReadiness and no code")]
    [MemberData(nameof(Reads))]
    public async Task Read_ShouldNeedViewPermission(string path)
    {
        // Arrange
        StoreCode(null);

        // Act
        var allowed = await SendAsync("GET", path, null, Token(Permissions.ViewTaxReadiness, null));
        var refused = await SendAsync("GET", path, null, Token(Permissions.VerifyTin, null));
        var anonymous = await SendAsync("GET", path, null, null);

        // Assert
        allowed.ShouldBe(HttpStatusCode.OK);
        refused.ShouldBe(HttpStatusCode.Forbidden);
        anonymous.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "Setting scholarships should need Tax.File and no two-factor code")]
    [InlineData(null, HttpStatusCode.Unauthorized, TestDisplayName = "Anonymous")]
    [InlineData(false, HttpStatusCode.Forbidden, TestDisplayName = "View only")]
    [InlineData(true, HttpStatusCode.NoContent, TestDisplayName = "Tax.File without a code")]
    public async Task SetScholarships_ShouldNeedFilePermission(bool? canFile, HttpStatusCode expected)
    {
        // Arrange
        StoreCode(null);
        var permission = canFile is true ? Permissions.FileTaxReturns : Permissions.ViewTaxReadiness;
        var token = canFile is null ? null : Token(permission, null);

        // Act
        var status = await SendAsync(
            "PUT",
            "/tax-years/2026/earnings/01JSTX1234567890ABCDEFGHJK/scholarships",
            """{"year":2026,"bowlerId":"01JSTX1234567890ABCDEFGHJK","scholarships":{"marks":[{"tournamentId":"01JSTX1234567890ABCDEFGHJM","isScholarship":true}]}}""",
            token);

        // Assert
        status.ShouldBe(expected);
    }
}
