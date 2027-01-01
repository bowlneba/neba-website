using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Services;

using Refit;

namespace Neba.Website.Tests.Services;

/// <summary>The registered side prize fund client on top of the service defaults, with only the network replaced.</summary>
[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesSidePrizeFundsClientTests : IDisposable
{
    private readonly FailingNetwork _network = new();
    private readonly ServiceProvider _provider;

    public ApiServicesSidePrizeFundsClientTests()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();

        // As AddServiceDefaults does for every client.
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());

        services.AddApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NebaApi:BaseUrl"] = "https://api.example.com" })
            .Build());

        // Refit sets its own primary handler per client, so the network is replaced after every client's setup.
        services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));

        services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            options.Retry.UseJitter = false;
        });

        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _network.Dispose();
    }

    [Fact(DisplayName = "A failed create should be sent once")]
    public async Task Create_ShouldNotRetry()
    {
        // Arrange
        var api = _provider.GetRequiredService<ISidePrizeFundsApi>();
        var request = CreateSidePrizeFundRequestFactory.Create();

        // Act
        using var response = await api.CreateAsync(request.TournamentId, request, TestContext.Current.CancellationToken);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        _network.Requests.Count.ShouldBe(1);
    }

    private sealed class FailingNetwork : HttpMessageHandler
    {
        public ConcurrentQueue<HttpMethod> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.Method);
            var content = new StringContent("{}", Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/problem+json");

            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = content, RequestMessage = request });
        }
    }
}