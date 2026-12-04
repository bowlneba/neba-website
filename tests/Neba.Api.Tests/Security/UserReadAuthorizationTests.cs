using System.Net;
using System.Net.Http.Headers;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Security;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class UserReadAuthorizationTests(SecurityDbContextFixture fixture)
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

    private async Task<HttpResponseMessage> GetAsync(string path, Permissions permission, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestAccessTokenFactory.Create(permissions: [permission]));

        return await _host.Client.SendAsync(request, ct);
    }

    [Theory(DisplayName = "A user read should answer someone with System.GetUsers and tell caches to keep nothing")]
    [InlineData("/security/users", TestDisplayName = "The list")]
    [InlineData("/security/users/counts", TestDisplayName = "The counts")]
    public async Task Get_ShouldReturn200AndNoStore_WithTheViewPermission(string path)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var response = await GetAsync(path, Permissions.GetUsers, ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    [Theory(DisplayName = "A user read should refuse someone without System.GetUsers")]
    [InlineData("/security/users", TestDisplayName = "The list")]
    [InlineData("/security/users/counts", TestDisplayName = "The counts")]
    [InlineData("/security/users/01000000000000000000000001", TestDisplayName = "One user")]
    public async Task Get_ShouldReturn403_WithoutTheViewPermission(string path)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var response = await GetAsync(path, Permissions.EditUser, ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
