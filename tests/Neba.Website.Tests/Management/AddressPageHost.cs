using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.ReferenceData;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management;

/// <summary>
/// What the address pages share. ApiExecutor turns a strict mock's "no setup" exception into a Failure, so a test must
/// verify the calls it depends on.
/// </summary>
internal abstract class AddressPageHost : IDisposable
{
    protected AddressPageHost()
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        Auth = Ctx.AddAuthorization();

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(LookupsApi.Object);
        Ctx.Services.AddSingleton(ReferenceData.Object);
        Ctx.Services.AddSingleton(Toasts);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        ReferenceData.Setup(x => x.GetUsStatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(UsStateResponseFactory.CreateAll().ToList());
    }

    public BunitContext Ctx { get; } = new();

    public BunitAuthorizationContext Auth { get; }

    public Mock<IAddressLookupsApi> LookupsApi { get; } = new(MockBehavior.Strict);

    public Mock<IReferenceDataService> ReferenceData { get; } = new(MockBehavior.Strict);

    public ToastService Toasts { get; } = new();

    public ApiResponses Responses { get; } = new();

    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    protected void SignIn(params string[] policies)
    {
        Auth.SetAuthorized("staff@example.com");
        Auth.SetPolicies(policies);
    }

    /// <summary>Answers lookups with <paramref name="respond"/>; returns the requests and tokens received.</summary>
    public List<(LookUpAddressRequest Request, CancellationToken Token)> SetupLookUp(
        Func<Task<IApiResponse<LookUpAddressResponse>>> respond)
    {
        var calls = new List<(LookUpAddressRequest, CancellationToken)>();
        LookupsApi.Setup(x => x.LookUpAddressAsync(It.IsAny<LookUpAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns((LookUpAddressRequest request, CancellationToken token) =>
            {
                calls.Add((request, token));
                return respond();
            });
        return calls;
    }

    /// <summary>Give matches distinct tokens when there is more than one: the factory default is a single token.</summary>
    public List<(LookUpAddressRequest Request, CancellationToken Token)> SetupLookUp(LookUpAddressResponse response)
    {
        var stub = Responses.Ok(response);
        return SetupLookUp(() => Task.FromResult(stub));
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Ctx.Dispose();
            Toasts.Dispose();
            Responses.Dispose();
        }
    }
}
