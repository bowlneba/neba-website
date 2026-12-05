using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Account.TwoFactor;

/// <summary>
/// The bUnit host for two-factor sign-in: strict Security API and cookie sync, the real token cache and session
/// replacement, and a signed-in user whose session did or did not use a code.
/// </summary>
internal sealed class TwoFactorPageHost : IDisposable
{
    public const string Email = "dana@bowlneba.com";

    private const string ModulePath = "./Account/TwoFactor/RecoveryCodesPanel.razor.js";

    public TwoFactorPageHost(bool signedInWithCode = false)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        Module = Ctx.JSInterop.SetupModule(ModulePath);
        Wiring = Module.SetupModule(invocation => invocation.Identifier == "initialize");

        List<Claim> claims = [new(ClaimTypes.Email, Email)];

        if (signedInWithCode)
        {
            claims.Add(new Claim(AuthenticationMethods.ClaimType, AuthenticationMethods.MultiFactor));
        }

        Auth = Ctx.AddAuthorization();
        Auth.SetAuthorized("dana").SetClaims([.. claims]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(CookieSync.Object);
        Ctx.Services.AddSingleton(TokenCache);
        Ctx.Services.AddScoped<SessionReplacement>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        Ctx.Services.AddSingleton<ToastService>();
    }

    public BunitContext Ctx { get; } = new();

    public BunitAuthorizationContext Auth { get; }

    public Mock<ISecurityApi> Api { get; } = new(MockBehavior.Strict);

    public Mock<ISessionCookieSync> CookieSync { get; } = new(MockBehavior.Strict);

    public SessionTokenCache TokenCache { get; } = new();

    /// <summary>The copy and download module.</summary>
    public BunitJSModuleInterop Module { get; }

    /// <summary>What the module's initialize returns.</summary>
    public BunitJSModuleInterop Wiring { get; }

    public ApiResponses Responses { get; } = new();

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}