using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Security;
using Neba.Api.Features.Memberships.GetFirstSeasonCounts;
using Neba.Api.Features.Memberships.GetMemberCounts;
using Neba.Api.Features.Memberships.ListMembershipYears;
using Neba.Api.Features.Memberships.ListNonRenewals;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Memberships;

using Npgsql;

namespace Neba.Api.Tests.Features.Memberships;

[IntegrationTest]
[Component("Memberships")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class MembershipYearsAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private GetMemberCountsQuery? _countsQuery;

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

        var years = new Mock<IQueryHandler<ListMembershipYearsQuery, IReadOnlyCollection<MembershipYearDto>>>(MockBehavior.Strict);
        years.Setup(h => h.HandleAsync(It.IsAny<ListMembershipYearsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([MembershipYearDtoFactory.Create()]);

        var counts = new Mock<IQueryHandler<GetMemberCountsQuery, MemberCountsDto>>(MockBehavior.Strict);
        counts.Setup(h => h.HandleAsync(It.IsAny<GetMemberCountsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetMemberCountsQuery, CancellationToken>((query, _) => _countsQuery = query)
            .ReturnsAsync(MemberCountsDtoFactory.Create());

        var nonRenewals = new Mock<IQueryHandler<ListNonRenewalsQuery, PagedResult<NonRenewalDto>>>(MockBehavior.Strict);
        nonRenewals.Setup(h => h.HandleAsync(It.IsAny<ListNonRenewalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<NonRenewalDto>([], 0));

        var firstSeason = new Mock<IQueryHandler<GetFirstSeasonCountsQuery, FirstSeasonCountsDto>>(MockBehavior.Strict);
        firstSeason.Setup(h => h.HandleAsync(It.IsAny<GetFirstSeasonCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(FirstSeasonCountsDtoFactory.Create());

        builder.Services.AddSingleton(years.Object);
        builder.Services.AddSingleton(firstSeason.Object);
        builder.Services.AddSingleton(nonRenewals.Object);
        builder.Services.AddSingleton(counts.Object);

        Type[] endpoints =
        [
            typeof(ListMembershipYearsEndpoint), typeof(GetMemberCountsEndpoint), typeof(ListNonRenewalsEndpoint),
            typeof(GetFirstSeasonCountsEndpoint)
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListMembershipYearsEndpoint).Assembly];
                options.Filter = endpoints.Contains;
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

    [Theory(DisplayName = "A membership read should need a token")]
    [InlineData("/membership-years", TestDisplayName = "Years")]
    [InlineData("/membership-years/2026/member-counts", TestDisplayName = "Member counts")]
    [InlineData("/membership-years/2026/non-renewals", TestDisplayName = "Not renewed")]
    [InlineData("/membership-years/2026/first-season-counts", TestDisplayName = "First season")]
    public async Task Get_ShouldReturn401_WithoutAToken(string path)
    {
        // Arrange

        // Act
        using var response = await GetAsync(path, accessToken: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A membership read should refuse another module's view permission")]
    [InlineData("/membership-years", TestDisplayName = "Years")]
    [InlineData("/membership-years/2026/member-counts", TestDisplayName = "Member counts")]
    [InlineData("/membership-years/2026/non-renewals", TestDisplayName = "Not renewed")]
    [InlineData("/membership-years/2026/first-season-counts", TestDisplayName = "First season")]
    public async Task Get_ShouldReturn403_WithoutTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewBowlerAddresses]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A membership read should succeed with Memberships.View and not be stored")]
    [InlineData("/membership-years", TestDisplayName = "Years")]
    [InlineData("/membership-years/2026/member-counts", TestDisplayName = "Member counts")]
    [InlineData("/membership-years/2026/non-renewals", TestDisplayName = "Not renewed")]
    [InlineData("/membership-years/2026/first-season-counts", TestDisplayName = "First season")]
    public async Task Get_ShouldReturn200AndNoStore_WithTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewMemberships]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    [Fact(DisplayName = "Member counts should bind every repeated excludeType")]
    public async Task Get_ShouldBindEveryExcludedType()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewMemberships]);
        string[] excluded = [MembershipType.New.Value, MembershipType.Renewal.Value];

        // Act
        using var response = await GetAsync(
            $"/membership-years/2026/member-counts?excludeType={excluded[0]}&excludeType={excluded[1]}", token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        _countsQuery.ShouldNotBeNull().ExcludedTypes.ShouldBe(excluded);
    }
}
