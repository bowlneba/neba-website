using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.Documents;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Services;

/// <summary>
/// The registered clients that carry addresses, run through the real factory pipeline on top of the service defaults,
/// with only the network replaced.
/// </summary>
[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesAddressClientTests : IDisposable
{
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";
    private const string CertificationNumber = "12345";
    private const string Street = "77 Made Up Lane";
    private const string Reason = "A made-up reason for the test.";

    private readonly NetworkStub _network = new();
    private readonly ResilienceOptionsRecorder _resilience = new();
    private readonly CircuitSessionStub _circuit = new();
    private readonly ServiceProvider _provider;

    public ApiServicesAddressClientTests()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();

        // As AddServiceDefaults does for every client.
        services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();
        });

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
        services.AddSingleton<IPostConfigureOptions<HttpStandardResilienceOptions>>(_resilience);

        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _circuit.Dispose();
        _network.Dispose();
    }

    private T Api<T>()
        where T : notnull
        => _provider.GetRequiredService<T>();

    private async Task<IApiResponse> CallAsync(string call)
    {
        var ct = TestContext.Current.CancellationToken;

        return call switch
        {
            "SaveBowlerAddress" => await Api<IBowlersApi>().SaveBowlerAddressAsync(BowlerId, SaveBowlerAddressRequestFactory.Create(), ct),
            "ResendBowlerAddress" => await Api<IBowlersApi>().ResendBowlerAddressAsync(BowlerId, ct),
            "GetBowlerAddress" => await Api<IBowlersApi>().GetBowlerAddressAsync(BowlerId, ct),
            "SaveCenterAddress" => await Api<IBowlingCentersApi>()
                .SaveBowlingCenterAddressAsync(CertificationNumber, SaveBowlingCenterAddressRequestFactory.Create(), ct),
            "GetCenterRecord" => await Api<IBowlingCentersApi>().GetBowlingCenterRecordAsync(CertificationNumber, ct),
            "LookUpAddress" => await Api<IAddressLookupsApi>().LookUpAddressAsync(LookUpAddressRequestFactory.Create(), ct),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, "Unknown call.")
        };
    }

    [Theory(DisplayName = "A failed save, send or lookup should be sent once")]
    [InlineData("SaveBowlerAddress", TestDisplayName = "Bowler save")]
    [InlineData("ResendBowlerAddress", TestDisplayName = "Bowler resend")]
    [InlineData("SaveCenterAddress", TestDisplayName = "Center save")]
    [InlineData("LookUpAddress", TestDisplayName = "Lookup")]
    public async Task UnsafeCall_ShouldNotRetry(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        _network.Requests.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "A failed read should be retried by one handler, not a stack of two")]
    [InlineData("GetBowlerAddress", TestDisplayName = "Bowler address")]
    [InlineData("GetCenterRecord", TestDisplayName = "Center record")]
    public async Task SafeCall_ShouldRetryThreeTimes(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        _network.Requests.Count.ShouldBe(4);
    }

    [Theory(DisplayName = "The lookup and documents clients should keep their own timeouts")]
    [InlineData("LookUpAddress", nameof(IAddressLookupsApi), 15, 20, 40, TestDisplayName = "Lookup")]
    [InlineData("Documents", nameof(IDocumentsApi), 30, 35, 60, TestDisplayName = "Documents")]
    public async Task Client_ShouldUseItsOwnTimeouts(string call, string clientName, int attempt, int total, int sampling)
    {
        // Arrange
        _network.Respond(HttpStatusCode.OK, "application/json", "{}");

        // Act
        if (call == "Documents")
        {
            using var document = await Api<IDocumentsApi>().GetDocumentAsync("bylaws", TestContext.Current.CancellationToken);
        }
        else
        {
            using var response = await CallAsync(call);
        }

        // Assert
        var options = _resilience.ForClient(clientName);
        options.AttemptTimeout.Timeout.ShouldBe(TimeSpan.FromSeconds(attempt));
        options.TotalRequestTimeout.Timeout.ShouldBe(TimeSpan.FromSeconds(total));
        options.CircuitBreaker.SamplingDuration.ShouldBe(TimeSpan.FromSeconds(sampling));
    }

    [Fact(DisplayName = "A client with its own resilience should still send the signed-in person's token")]
    public async Task Client_ShouldStillSendTheBearerToken()
    {
        // Arrange
        var token = _circuit.SignIn(_provider);
        _network.Respond(HttpStatusCode.NoContent, "application/json", string.Empty);

        // Act
        using var response = await CallAsync("SaveBowlerAddress");

        // Assert
        _network.Requests.ShouldHaveSingleItem().ShouldBe($"Bearer {token}");
    }

    private static ApiExecutor Executor(FakeLogger<ApiExecutor> logger)
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        return new ApiExecutor(stopwatch.Object, new StubNavigationManager(), logger);
    }

    [Theory(DisplayName = "A refused save should keep its reason")]
    [InlineData("SaveBowlerAddress", HttpStatusCode.UnprocessableEntity, ErrorOr.ErrorType.Validation, TestDisplayName = "422 on a bowler")]
    [InlineData("SaveCenterAddress", HttpStatusCode.Conflict, ErrorOr.ErrorType.Conflict, TestDisplayName = "409 on a center")]
    public async Task RefusedSave_ShouldKeepItsReason(string call, HttpStatusCode status, ErrorOr.ErrorType type)
    {
        // Arrange
        _network.Respond(status, "application/problem+json", $$"""{"errors":[{"name":"generalErrors","reason":"{{Reason}}"}]}""");

        // Act
        var result = await Executor(new FakeLogger<ApiExecutor>())
            .ExecuteAsync("Addresses", call, _ => CallAsync(call), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(type);
        result.FirstError.Description.ShouldBe(Reason);
    }

    [Theory(DisplayName = "A broken or failed address response should leave no address in the error or the log")]
    [InlineData(HttpStatusCode.OK, "application/json", "{\"street\":\"" + Street + "\",", TestDisplayName = "Success that fails to parse")]
    [InlineData(HttpStatusCode.OK, "application/json", "{\"street\":\"" + Street + "\"}", TestDisplayName = "Success with missing fields")]
    [InlineData(HttpStatusCode.InternalServerError, "application/problem+json", "{\"detail\":\"" + Street + "\"}", TestDisplayName = "500 problem details")]
    [InlineData(HttpStatusCode.InternalServerError, "text/plain", Street, TestDisplayName = "500 text")]
    [InlineData(HttpStatusCode.BadRequest, "text/plain", Street, TestDisplayName = "400 that is not problem details")]
    public async Task BrokenResponse_ShouldNotLeakAnAddress(HttpStatusCode status, string mediaType, string body)
    {
        // Arrange
        _network.Respond(status, mediaType, body);
        var logger = new FakeLogger<ApiExecutor>();
        var api = Api<IBowlersApi>();
        IApiResponse? seen = null;

        // Act
        var result = await Executor(logger).ExecuteAsync(
            "Bowlers",
            "GetBowlerAddressAsync",
            async ct =>
            {
                var response = await api.GetBowlerAddressAsync(BowlerId, ct);
                seen = response;
                return response;
            },
            TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Description.ShouldNotContain(Street);
        seen.ShouldNotBeNull().HasResponseError(out var error).ShouldBeTrue();
        error.Content.ShouldBeNull();
        error.ToString().ShouldNotContain(Street);
        // Refit parses problem details into a second property, which clearing the raw body must not leave behind.
        (error as ValidationApiException)?.Content?.Detail.ShouldBeNull();
        logger.Collector.GetSnapshot().ShouldAllBe(record =>
            !record.Message.Contains(Street) && (record.Exception == null || !record.Exception.ToString().Contains(Street)));
    }

    private sealed class NetworkStub : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _mediaType = "application/json";
        private string _body = "{}";

        // The Authorization header of each request sent, empty when there was none.
        public ConcurrentQueue<string> Requests { get; } = new();

        public void Respond(HttpStatusCode status, string mediaType, string body)
            => (_status, _mediaType, _body) = (status, mediaType, body);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.Headers.Authorization?.ToString() ?? string.Empty);
            var content = new StringContent(_body, Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue(_mediaType);

            return Task.FromResult(new HttpResponseMessage(_status) { Content = content, RequestMessage = request });
        }
    }

    private sealed class ResilienceOptionsRecorder : IPostConfigureOptions<HttpStandardResilienceOptions>
    {
        private readonly ConcurrentDictionary<string, HttpStandardResilienceOptions> _options = new();

        public void PostConfigure(string? name, HttpStandardResilienceOptions options)
            => _options[name ?? string.Empty] = options;

        public HttpStandardResilienceOptions ForClient(string clientName)
            => _options.Single(pair => pair.Key.Contains(clientName, StringComparison.Ordinal)).Value;
    }

    private sealed class CircuitSessionStub : IDisposable
    {
        private ServiceProvider? _circuit;

        public string SignIn(IServiceProvider provider)
        {
            var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(
                    $"{{\"exp\":{DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()}}}"))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var token = $"header.{payload}.";

            var cache = new SessionTokenCache();
            cache.Set(new SessionTokens("user", "user@example.com", token, "refresh"));

            _circuit = new ServiceCollection()
                .AddSingleton(cache)
                .AddSingleton(new Mock<ISessionCookieSync>(MockBehavior.Strict).Object)
                .BuildServiceProvider();
            provider.GetRequiredService<CircuitServicesAccessor>().Services = _circuit;

            return token;
        }

        public void Dispose() => _circuit?.Dispose();
    }
}
