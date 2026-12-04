using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class TwoFactorSelfServiceEndpointIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private SecurityApiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _host = await SecurityApiHost.StartAsync(fixture.ConnectionString);
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "The status should be refused without a token")]
    public async Task GetStatus_ShouldReturn401_WithoutAToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var response = await _host.Client.GetAsync(new Uri("/security/me/two-factor", UriKind.Relative), ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "The status should answer the token's user and tell caches to keep nothing")]
    public async Task GetStatus_ShouldReturnTheCallersStatus_AndNoStore()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        ApplicationUser user;
        await using (var scope = _host.App.Services.CreateAsyncScope())
        {
            (user, _) = await TwoFactorUserSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/security/me/two-factor");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestAccessTokenFactory.Create(userId: user.Id));

        // Act
        using var response = await _host.Client.SendAsync(request, ct);
        var status = await response.Content.ReadFromJsonAsync<GetTwoFactorStatusResponse>(ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        status.ShouldBe(GetTwoFactorStatusResponseFactory.Create());
    }
}