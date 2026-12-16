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
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.TaxReporting.ChangeLegalName;
using Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;
using Neba.Api.Features.TaxReporting.CheckTin;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.TaxReporting.GetTaxProfile;
using Neba.Api.Features.TaxReporting.GetTaxProfileCounts;
using Neba.Api.Features.TaxReporting.GetTaxYear;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Features.TaxReporting.ListTaxYears;
using Neba.Api.Features.TaxReporting.ListTinDifferences;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.TaxReporting.ReturnToSoftware;
using Neba.Api.Features.TaxReporting.VerifyTinManually;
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
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class TaxYearsAuthorizationTests(SecurityDbContextFixture fixture)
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

        var years = new Mock<IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>>>(MockBehavior.Strict);
        years.Setup(h => h.HandleAsync(It.IsAny<ListTaxYearsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TaxYearDtoFactory.Create()]);
        var year = new Mock<IQueryHandler<GetTaxYearQuery, TaxYearDetailDto>>(MockBehavior.Strict);
        year.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxYearDetailDtoFactory.Create());
        var list = new Mock<IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>>(MockBehavior.Strict);
        list.Setup(h => h.HandleAsync(It.IsAny<ListYearlyEarningsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<YearlyEarningsListItemDto>([], 0));
        var bowler = new Mock<IQueryHandler<GetBowlerYearlyEarningsQuery, ErrorOr<BowlerYearlyEarningsDto>>>(MockBehavior.Strict);
        bowler.Setup(h => h.HandleAsync(It.IsAny<GetBowlerYearlyEarningsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BowlerYearlyEarningsDtoFactory.Create());
        var readiness = new Mock<IQueryHandler<GetTaxYearReadinessQuery, TaxYearReadinessDto>>(MockBehavior.Strict);
        readiness.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearReadinessQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxYearReadinessDtoFactory.Create());
        var counts = new Mock<IQueryHandler<GetYearlyEarningsCountsQuery, YearlyEarningsCountsDto>>(MockBehavior.Strict);
        counts.Setup(h => h.HandleAsync(It.IsAny<GetYearlyEarningsCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(YearlyEarningsCountsDtoFactory.Create());

        var profile = new Mock<IQueryHandler<GetTaxProfileQuery, TaxProfileDto?>>(MockBehavior.Strict);
        profile.Setup(h => h.HandleAsync(It.IsAny<GetTaxProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxProfileDtoFactory.Create());
        var profileCounts = new Mock<IQueryHandler<GetTaxProfileCountsQuery, int>>(MockBehavior.Strict);
        profileCounts.Setup(h => h.HandleAsync(It.IsAny<GetTaxProfileCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        var differences = new Mock<IQueryHandler<ListTinDifferencesQuery, IReadOnlyCollection<TinDifferenceDto>>>(MockBehavior.Strict);
        differences.Setup(h => h.HandleAsync(It.IsAny<ListTinDifferencesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var check = new Mock<Neba.Api.Messaging.ICommandHandler<CheckTinCommand, TinCheckDto>>(MockBehavior.Strict);
        check.Setup(h => h.HandleAsync(It.IsAny<CheckTinCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<TinCheckDto>)TinCheckDtoFactory.Create());
        var checkAll = new Mock<Neba.Api.Messaging.ICommandHandler<CheckAllUnverifiedTinsCommand, int>>(MockBehavior.Strict);
        checkAll.Setup(h => h.HandleAsync(It.IsAny<CheckAllUnverifiedTinsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<int>)1);

        var verify = new Mock<Neba.Api.Messaging.ICommandHandler<VerifyTinManuallyCommand, Updated>>(MockBehavior.Strict);
        verify.Setup(h => h.HandleAsync(It.IsAny<VerifyTinManuallyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var rename = new Mock<Neba.Api.Messaging.ICommandHandler<ChangeLegalNameCommand, Updated>>(MockBehavior.Strict);
        rename.Setup(h => h.HandleAsync(It.IsAny<ChangeLegalNameCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var returnToSoftware = new Mock<Neba.Api.Messaging.ICommandHandler<ReturnToSoftwareCommand, Updated>>(MockBehavior.Strict);
        returnToSoftware.Setup(h => h.HandleAsync(It.IsAny<ReturnToSoftwareCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        builder.Services.AddSingleton(verify.Object);
        builder.Services.AddSingleton(rename.Object);
        builder.Services.AddSingleton(returnToSoftware.Object);
        builder.Services.AddSingleton(check.Object);
        builder.Services.AddSingleton(checkAll.Object);
        builder.Services.AddSingleton(profile.Object);
        builder.Services.AddSingleton(profileCounts.Object);
        builder.Services.AddSingleton(differences.Object);
        builder.Services.AddSingleton(years.Object);
        builder.Services.AddSingleton(year.Object);
        builder.Services.AddSingleton(list.Object);
        builder.Services.AddSingleton(counts.Object);
        builder.Services.AddSingleton(bowler.Object);
        builder.Services.AddSingleton(readiness.Object);

        Type[] endpoints =
        [
            typeof(ListTaxYearsEndpoint), typeof(GetTaxYearEndpoint), typeof(ListYearlyEarningsEndpoint),
            typeof(GetYearlyEarningsCountsEndpoint), typeof(GetBowlerYearlyEarningsEndpoint), typeof(GetTaxYearReadinessEndpoint),
            typeof(GetTaxProfileEndpoint), typeof(GetTaxProfileCountsEndpoint), typeof(ListTinDifferencesEndpoint),
            typeof(CheckTinEndpoint), typeof(CheckAllUnverifiedTinsEndpoint),
            typeof(VerifyTinManuallyEndpoint), typeof(ChangeLegalNameEndpoint), typeof(ReturnToSoftwareEndpoint)
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListTaxYearsEndpoint).Assembly];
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

    [Theory(DisplayName = "A tax year read should need a token")]
    [InlineData("/tax-years", TestDisplayName = "Years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Year summary")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Earnings list")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData($"/tax-years/2026/earnings/{BowlerId}", TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    [InlineData("/tax-profiles/counts", TestDisplayName = "Profile counts")]
    [InlineData("/tax-profiles/differences", TestDisplayName = "Differences")]
    [InlineData($"/tax-profiles/{BowlerId}", TestDisplayName = "Tax record")]
    public async Task Get_ShouldReturn401_WithoutAToken(string path)
    {
        // Arrange

        // Act
        using var response = await GetAsync(path, accessToken: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A tax year read should refuse another module's view permission")]
    [InlineData("/tax-years", TestDisplayName = "Years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Year summary")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Earnings list")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData($"/tax-years/2026/earnings/{BowlerId}", TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    [InlineData("/tax-profiles/counts", TestDisplayName = "Profile counts")]
    [InlineData("/tax-profiles/differences", TestDisplayName = "Differences")]
    [InlineData($"/tax-profiles/{BowlerId}", TestDisplayName = "Tax record")]
    public async Task Get_ShouldReturn403_WithoutTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewBowlerAddresses]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A tax year read should succeed with Tax.ViewReadiness and not be stored")]
    [InlineData("/tax-years", TestDisplayName = "Years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Year summary")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Earnings list")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData($"/tax-years/2026/earnings/{BowlerId}", TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    [InlineData("/tax-profiles/counts", TestDisplayName = "Profile counts")]
    [InlineData("/tax-profiles/differences", TestDisplayName = "Differences")]
    [InlineData($"/tax-profiles/{BowlerId}", TestDisplayName = "Tax record")]
    public async Task Get_ShouldReturn200AndNoStore_WithTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewTaxReadiness]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    private async Task<HttpResponseMessage> PostAsync(string path, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "Sending a TIN check should need a token and Tax.VerifyTin")]
    [InlineData($"/tax-profiles/{BowlerId}/tin-checks", HttpStatusCode.OK, TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/tin-checks", HttpStatusCode.Accepted, TestDisplayName = "Check all")]
    public async Task Post_ShouldNeedVerifyTin(string path, HttpStatusCode success)
    {
        // Arrange
        var viewer = TestAccessTokenFactory.Create(permissions: [Permissions.ViewTaxReadiness]);
        var verifier = TestAccessTokenFactory.Create(permissions: [Permissions.VerifyTin]);

        // Act
        using var anonymous = await PostAsync(path, accessToken: null);
        using var refused = await PostAsync(path, viewer);
        using var allowed = await PostAsync(path, verifier);

        // Assert
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        allowed.StatusCode.ShouldBe(success);
        allowed.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    [Theory(DisplayName = "A staff change should need Tax.VerifyTin and a recent two-factor code")]
    [InlineData($"/tax-profiles/{BowlerId}/manual-verification", TestDisplayName = "Verify")]
    public async Task Put_ShouldNeedARecentCode(string path)
    {
        // Arrange
        var passwordOnly = TestAccessTokenFactory.Create(permissions: [Permissions.VerifyTin]);
        using var request = new HttpRequestMessage(HttpMethod.Put, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", passwordOnly);
        using var anonymousRequest = new HttpRequestMessage(HttpMethod.Put, path);

        // Act
        using var anonymous = await _client.SendAsync(anonymousRequest, TestContext.Current.CancellationToken);
        using var refused = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A name change or return should need only Tax.VerifyTin at the door")]
    [InlineData($"/tax-profiles/{BowlerId}/legal-name",
        """{"bowlerId":"01JSTX1234567890ABCDEFGHJK","legalName":{"firstName":"Morgan","lastName":"Okafor","reason":"Matches the card.","version":1}}""",
        TestDisplayName = "Rename")]
    [InlineData($"/tax-profiles/{BowlerId}/name-owner",
        """{"bowlerId":"01JSTX1234567890ABCDEFGHJK","nameOwner":{"owner":"Software","reason":"Fixed in the Software.","version":1}}""",
        TestDisplayName = "Return")]
    public async Task Put_ShouldNeedOnlyThePermission(string path, string body)
    {
        // Arrange
        using var refusedRequest = new HttpRequestMessage(HttpMethod.Put, path);
        refusedRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestAccessTokenFactory.Create(permissions: [Permissions.ViewTaxReadiness]));
        using var allowedRequest = new HttpRequestMessage(HttpMethod.Put, path);
        allowedRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestAccessTokenFactory.Create(permissions: [Permissions.VerifyTin]));
        allowedRequest.Content = new StringContent(body, Encoding.UTF8, MediaTypeNames.Application.Json);

        // Act
        using var refused = await _client.SendAsync(refusedRequest, TestContext.Current.CancellationToken);
        using var allowed = await _client.SendAsync(allowedRequest, TestContext.Current.CancellationToken);

        // Assert
        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        allowed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Theory(DisplayName = "A staff change with Tax.VerifyTin and a recent two-factor code should succeed")]
    [InlineData($"/tax-profiles/{BowlerId}/manual-verification",
        """{"bowlerId":"01JSTX1234567890ABCDEFGHJK","verification":{"reason":"Checked against a signed W-9.","version":1}}""",
        TestDisplayName = "Verify")]
    [InlineData($"/tax-profiles/{BowlerId}/legal-name",
        """{"bowlerId":"01JSTX1234567890ABCDEFGHJK","legalName":{"firstName":"Morgan","lastName":"Okafor","reason":"Matches the card.","version":1}}""",
        TestDisplayName = "Rename")]
    [InlineData($"/tax-profiles/{BowlerId}/name-owner",
        """{"bowlerId":"01JSTX1234567890ABCDEFGHJK","nameOwner":{"owner":"Software","reason":"Fixed in the Software.","version":1}}""",
        TestDisplayName = "Return")]
    public async Task Put_ShouldSucceed_WithARecentCode(string path, string body)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [Permissions.VerifyTin],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: DateTimeOffset.UtcNow);
        using var request = new HttpRequestMessage(HttpMethod.Put, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(body, Encoding.UTF8, MediaTypeNames.Application.Json);

        // Act
        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}