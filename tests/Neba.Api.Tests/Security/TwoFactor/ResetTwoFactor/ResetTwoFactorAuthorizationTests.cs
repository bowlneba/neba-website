using System.Net;
using System.Net.Http.Headers;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Discord;
using Neba.Api.Email;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.ResetTwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class ResetTwoFactorAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly Mock<IDiscordNotifier> _discordNotifier = new(MockBehavior.Strict);

    private SecurityApiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _host = await SecurityApiHost.StartAsync(
            fixture.ConnectionString,
            services => services
                .AddSingleton(_emailSender.Object)
                .AddSingleton(_discordNotifier.Object));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    private async Task<ApplicationUser> SeedTwoFactorUserAsync(string? role = null)
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var (user, _) = await TwoFactorUserSeeder.SeedAsync(userManager);

        if (role is not null)
        {
            (await userManager.AddToRoleAsync(user, role)).Succeeded.ShouldBeTrue();
        }

        return user;
    }

    private async Task<HttpStatusCode> ResetAsync(Ulid userId, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/security/users/{userId}/two-factor");

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        using var response = await _host.Client.SendAsync(request, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    [Fact(DisplayName = "A reset should be refused without a token")]
    public async Task Reset_ShouldReturn401_WithoutAToken()
    {
        // Arrange
        var userId = Ulid.NewUlid();

        // Act
        var status = await ResetAsync(userId, accessToken: null);

        // Assert
        status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "A reset should be refused without System.EditUser")]
    public async Task Reset_ShouldReturn403_WithoutThePermission()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.GetUsers]);

        // Act
        var status = await ResetAsync(Ulid.NewUlid(), token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "A reset should answer 204 with System.EditUser")]
    public async Task Reset_ShouldReturn204_WithThePermission()
    {
        // Arrange
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Returns(Task.CompletedTask);
        _discordNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), CancellationToken.None))
            .Returns(Task.CompletedTask);
        var target = await SeedTwoFactorUserAsync();
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.EditUser]);

        // Act
        var status = await ResetAsync(target.Id, token);

        // Assert
        status.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "A caller whose token still says Admin, but who no longer is, should not reset an Admin")]
    public async Task Reset_ShouldReturn403_WhenTheCallerWasDemoted()
    {
        // Arrange
        var target = await SeedTwoFactorUserAsync(Roles.Admin);
        var token = TestAccessTokenFactory.Create(roles: [Roles.Admin], permissions: [Permissions.EditUser]);

        // Act
        var status = await ResetAsync(target.Id, token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }
}