using System.Net;
using System.Text;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.TestFactory.ReferenceData;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.TinMatching;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

internal sealed class BowlerTaxRecordHost : IDisposable
{
    public const string BowlerId = "01JSTX1234567890ABCDEFGHJK";

    public BowlerTaxRecordHost(bool canVerify = true, bool canVerifyAddresses = false)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        var auth = Ctx.AddAuthorization();
        auth.SetAuthorized("staff");
        string[] tin = canVerify ? [Permissions.VerifyTin.PolicyName] : [];
        string[] address = canVerifyAddresses
            ? [Permissions.ViewBowlerAddresses.PolicyName, Permissions.VerifyBowlerAddresses.PolicyName]
            : [];
        auth.SetPolicies([.. tin, .. address]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        var timeZone = new Mock<IClientTimeZoneService>(MockBehavior.Strict);
        timeZone.Setup(x => x.ToLocalAsync(It.IsAny<DateTimeOffset>())).ReturnsAsync((DateTimeOffset utc) => utc);

        CookieSync.Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        ReferenceData.Setup(x => x.GetUsStatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(UsStateResponseFactory.CreateAll().ToList());
        ReferenceData.Setup(x => x.GetCanadianProvincesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CanadianProvinceResponseFactory.CreateAll().ToList());

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(Bowlers.Object);
        Ctx.Services.AddSingleton(Lookups.Object);
        Ctx.Services.AddSingleton(ReferenceData.Object);
        Ctx.Services.AddSingleton(Security.Object);
        Ctx.Services.AddSingleton(CookieSync.Object);
        Ctx.Services.AddSingleton(new SessionTokenCache());
        Ctx.Services.AddScoped<SessionReplacement>();
        Ctx.Services.AddSingleton(timeZone.Object);
        Ctx.Services.AddSingleton<TimeProvider>(Time);
        Ctx.Services.AddSingleton<ToastService>();
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public BunitContext Ctx { get; } = new();
    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);
    public Mock<IBowlersApi> Bowlers { get; } = new(MockBehavior.Strict);
    public Mock<IAddressLookupsApi> Lookups { get; } = new(MockBehavior.Strict);
    public Mock<IReferenceDataService> ReferenceData { get; } = new(MockBehavior.Strict);
    public Mock<ISecurityApi> Security { get; } = new(MockBehavior.Strict);
    public Mock<ISessionCookieSync> CookieSync { get; } = new(MockBehavior.Strict);
    public FakeTimeProvider Time { get; } = new();
    public ApiResponses Responses { get; } = new();
    public int ProfileCalls { get; private set; }
    public ToastService Toasts => Ctx.Services.GetRequiredService<ToastService>();

    public static TaxProfileResponse Profile(string status, string owner = NameOwnerValues.Software, uint version = 3)
        => TaxProfileResponseFactory.Create() with
        {
            BowlerId = BowlerId,
            Status = status,
            Owner = owner,
            Version = version,
            TriesLeft = 2,
            HasSoftwareRecord = true,
            Verification = null,
            History = [],
            Differences = [],
            LastErrorCode = null,
        };

    /// <summary>The loads return <paramref name="profiles"/> in order, then repeat the last.</summary>
    public void SetupProfiles(params TaxProfileResponse[] profiles)
    {
        var queue = new Queue<TaxProfileResponse>(profiles);
        Api.Setup(x => x.GetTaxProfileAsync(BowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                ProfileCalls++;
                return Responses.Ok(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
            });
    }

    public void SetupCodePrompt()
    {
        Security.Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(GetTwoFactorStatusResponseFactory.Create()));
        Security.Setup(x => x.VerifyTwoFactorCodeAsync(It.IsAny<Neba.Api.Contracts.Security.VerifyTwoFactorCode.VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(VerifyTwoFactorCodeResponseFactory.Create()));
    }

    public static async Task<IApiResponse> RecentCodeRefusalAsync()
    {
        const string body = "{\"status\":403,\"code\":\"Security.RecentTwoFactorCodeRequired\",\"detail\":\"This action needs a recent two-factor code.\"}";
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://api.example.com/test");
        using var response = new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/problem+json"),
        };
        var error = await ApiException.Create(request, HttpMethod.Put, response, new RefitSettings());

        return new StubApiResponse<object> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.Forbidden, Error = error };
    }

    public IRenderedComponent<BowlerTaxRecord> Render()
        => Ctx.Render<BowlerTaxRecord>(p => p.Add(x => x.BowlerId, BowlerId));

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}