using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.TurnOffTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Services;

/// <summary>
/// The registered security client, run through the real factory pipeline on top of the service defaults, with only
/// the network replaced.
/// </summary>
[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesSecurityClientTests : IDisposable
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly NetworkStub _network = new();
    private readonly ResilienceOptionsRecorder _resilience = new();
    private readonly ServiceProvider _provider;

    public ApiServicesSecurityClientTests()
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
        services.AddSingleton<IPostConfigureOptions<HttpStandardResilienceOptions>>(_resilience);

        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _network.Dispose();
    }

    private ISecurityApi Api => _provider.GetRequiredService<ISecurityApi>();

    private async Task<IApiResponse> CallAsync(string verb)
    {
        var ct = TestContext.Current.CancellationToken;

        return verb switch
        {
            "POST" => await Api.ReplaceRecoveryCodesAsync(ReplaceRecoveryCodesRequestFactory.Create(), ct),
            "PUT" => await Api.ConfirmTwoFactorSetupAsync(ConfirmTwoFactorSetupRequestFactory.Create(), ct),
            "DELETE" => await Api.TurnOffTwoFactorAsync(TurnOffTwoFactorRequestFactory.Create(), ct),
            "GET" => await Api.GetTwoFactorStatusAsync(ct),
            _ => throw new ArgumentOutOfRangeException(nameof(verb), verb, "Unknown call.")
        };
    }

    [Theory(DisplayName = "A security write that fails in a way worth retrying should still be sent once")]
    [InlineData("POST", HttpStatusCode.InternalServerError, TestDisplayName = "POST on 500")]
    [InlineData("POST", HttpStatusCode.RequestTimeout, TestDisplayName = "POST on 408")]
    [InlineData("POST", HttpStatusCode.TooManyRequests, TestDisplayName = "POST on 429")]
    [InlineData("PUT", HttpStatusCode.InternalServerError, TestDisplayName = "PUT on 500")]
    [InlineData("PUT", HttpStatusCode.RequestTimeout, TestDisplayName = "PUT on 408")]
    [InlineData("PUT", HttpStatusCode.TooManyRequests, TestDisplayName = "PUT on 429")]
    [InlineData("DELETE", HttpStatusCode.InternalServerError, TestDisplayName = "DELETE on 500")]
    [InlineData("DELETE", HttpStatusCode.RequestTimeout, TestDisplayName = "DELETE on 408")]
    [InlineData("DELETE", HttpStatusCode.TooManyRequests, TestDisplayName = "DELETE on 429")]
    public async Task UnsafeCall_ShouldNotRetry(string verb, HttpStatusCode status)
    {
        // Arrange
        _network.Respond(status, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(verb);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        _network.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A failed status read should be retried by one handler, not a stack of two")]
    public async Task SafeCall_ShouldRetryThreeTimes()
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync("GET");

        // Assert
        _network.Count.ShouldBe(4);
    }

    [Fact(DisplayName = "The security client should wait long enough for Key Vault and email")]
    public async Task Client_ShouldUseItsOwnTimeouts()
    {
        // Arrange
        _network.Respond(HttpStatusCode.NoContent, "application/json", string.Empty);

        // Act
        using var response = await CallAsync("DELETE");

        // Assert
        var options = _resilience.ForClient(nameof(ISecurityApi));
        options.AttemptTimeout.Timeout.ShouldBe(TimeSpan.FromSeconds(30));
        options.TotalRequestTimeout.Timeout.ShouldBe(TimeSpan.FromSeconds(35));
        options.CircuitBreaker.SamplingDuration.ShouldBe(TimeSpan.FromSeconds(60));
    }

    private async Task<(ErrorOr.ErrorOr<ErrorOr.Success> Result, TurnOffTwoFactorResponse? Body)> TurnOffAsync()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);
        var executor = new ApiExecutor(stopwatch.Object, new StubNavigationManager(), new FakeLogger<ApiExecutor>());
        TurnOffTwoFactorResponse? body = null;

        // The generic overload treats a success with no body as a failure, so the body is captured inside the call.
        var result = await executor.ExecuteAsync(
            "Security",
            "TurnOffTwoFactorAsync",
            async Task<IApiResponse> (ct) =>
            {
                var response = await Api.TurnOffTwoFactorAsync(TurnOffTwoFactorRequestFactory.Create(), ct);
                body = response.Content;
                return response;
            },
            TestContext.Current.CancellationToken);

        return (result, body);
    }

    [Fact(DisplayName = "Turning off what is already off should succeed with no body")]
    public async Task TurnOff_ShouldSucceedWithNoBody_On204()
    {
        // Arrange
        _network.Respond(HttpStatusCode.NoContent, "application/json", string.Empty);

        // Act
        var (result, body) = await TurnOffAsync();

        // Assert
        result.IsError.ShouldBeFalse();
        body.ShouldBeNull();
    }

    [Fact(DisplayName = "Turning off should hand back the new tokens")]
    public async Task TurnOff_ShouldCaptureTheTokens_On200()
    {
        // Arrange
        var expected = TurnOffTwoFactorResponseFactory.Create();
        _network.Respond(
            HttpStatusCode.OK, "application/json", JsonSerializer.Serialize(expected, Web));

        // Act
        var (result, body) = await TurnOffAsync();

        // Assert
        result.IsError.ShouldBeFalse();
        body.ShouldBe(expected);
    }

    private sealed class NetworkStub : HttpMessageHandler
    {
        private readonly ConcurrentQueue<HttpMethod> _requests = new();
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _mediaType = "application/json";
        private string _body = "{}";

        public int Count => _requests.Count;

        public void Respond(HttpStatusCode status, string mediaType, string body)
            => (_status, _mediaType, _body) = (status, mediaType, body);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _requests.Enqueue(request.Method);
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
}