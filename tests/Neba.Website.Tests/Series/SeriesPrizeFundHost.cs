using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Contracts.Series.GetPrizeFund;
using Neba.TestFactory.Series;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Series;
using Neba.Website.Server.Services;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Series;

/// <summary>The bUnit host for the Prize Fund page: strict Series API and a Series.ManagePayouts viewer.</summary>
internal sealed class SeriesPrizeFundHost : IDisposable
{
    public const string SeriesId = "01JBQ5Y7K3M9N2P4R6T8V0W1X0";

    private readonly List<IDisposable> _disposables = [];

    public SeriesPrizeFundHost()
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        Auth = Ctx.AddAuthorization();
        Auth.SetAuthorized("test-user");
        Auth.SetPolicies(Permissions.ManagePayouts.PolicyName);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        Ctx.Services.AddSingleton(Toasts);
        Ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public BunitContext Ctx { get; } = new();

    public BunitAuthorizationContext Auth { get; }

    public Mock<ISeriesApi> Api { get; } = new(MockBehavior.Strict);

    public ToastService Toasts { get; } = new();

    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    public void Dispose()
    {
        Ctx.Dispose();
        Toasts.Dispose();
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }

    public IRenderedComponent<SeriesPrizeFund> Render() => Ctx.Render<SeriesPrizeFund>(p => p.Add(x => x.Id, SeriesId));

    public void SetupSeries()
    {
        var response = Track(HttpStatusCode.OK, SeriesDetailResponseFactory.Create(id: SeriesId, name: "Spring Series"));
        Api.Setup(x => x.GetSeriesAsync(SeriesId, It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    public void SetupSeriesStatus(HttpStatusCode status)
    {
        var response = Track<Neba.Api.Contracts.Series.GetSeries.SeriesDetailResponse>(status, null);
        Api.Setup(x => x.GetSeriesAsync(SeriesId, It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    public void SetupFund(PrizeFundResponse fund)
    {
        var response = Track(HttpStatusCode.OK, fund);
        Api.Setup(x => x.GetPrizeFundAsync(SeriesId, It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    public void SetupFundStatus(HttpStatusCode status)
    {
        var response = Track<PrizeFundResponse>(status, null);
        Api.Setup(x => x.GetPrizeFundAsync(SeriesId, It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    /// <summary>Sets up the save; returns the requests it receives.</summary>
    public List<EditPrizeFundRequest> SetupSave(IApiResponse response)
    {
        var requests = new List<EditPrizeFundRequest>();
        Api.Setup(x => x.EditPrizeFundAsync(SeriesId, It.IsAny<EditPrizeFundRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, EditPrizeFundRequest request, CancellationToken _) =>
            {
                requests.Add(request);
                return Task.FromResult(response);
            });

        return requests;
    }

    public IApiResponse NoContent()
    {
        var response = new StubApiResponse<object> { IsSuccessStatusCode = true, StatusCode = HttpStatusCode.NoContent };
        _disposables.Add(response);

        return response;
    }

    public async Task<IApiResponse> RejectedAsync(HttpStatusCode status, string message)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://api.example.com/series");
        using var body = new HttpResponseMessage(status)
        {
            Content = new StringContent("{\"status\":" + (int)status + ",\"title\":\"Error\",\"errors\":[{\"name\":\"generalErrors\",\"reason\":\"" + message + "\"}]}"),
        };
        var response = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = status,
            Error = await ApiException.Create(request, HttpMethod.Put, body, new RefitSettings()),
        };
        _disposables.Add(response);

        return response;
    }

    private StubApiResponse<T> Track<T>(HttpStatusCode status, T? content)
        where T : class
    {
        var response = new StubApiResponse<T>
        {
            IsSuccessStatusCode = (int)status is >= 200 and < 300,
            StatusCode = status,
            Content = content,
        };
        _disposables.Add(response);

        return response;
    }
}