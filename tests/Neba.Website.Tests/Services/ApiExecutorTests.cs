using System.Diagnostics;
using System.Diagnostics.Metrics;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Server.Telemetry.Metrics;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

#pragma warning disable CA2000 // StubApiResponse<T>.Dispose() is a documented no-op (Refit.Testing owns no resources); disposal is optional here.

namespace Neba.Website.Tests.Services;

[UnitTest]
[Component("Website.Services")]
public sealed class ApiExecutorTests
{
    private readonly ApiExecutor _executor;
    private readonly Mock<IStopwatchProvider> _stopwatchProviderMock;
    private readonly StubNavigationManager _navigationManager;
    private readonly FakeLogger<ApiExecutor> _logger;

    public ApiExecutorTests()
    {
        _stopwatchProviderMock = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        _navigationManager = new StubNavigationManager();
        _logger = new FakeLogger<ApiExecutor>();
        _executor = new ApiExecutor(
            _stopwatchProviderMock.Object,
            _navigationManager,
            _logger
        );
    }

    [Fact(DisplayName = "Should return success result when API call succeeds")]
    public async Task ExecuteAsync_ShouldReturnSuccess_WhenApiCallSucceeds()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const string expectedData = "test data";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = expectedData,
            StatusCode = System.Net.HttpStatusCode.OK
        };

        var apiCallMock = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock)
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCallMock, cancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(expectedData);
    }

    [Fact(DisplayName = "Should return failure when API response is not success")]
    public async Task ExecuteAsync_ShouldReturnFailure_WhenApiResponseNotSuccess()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(100);
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.BadRequest,
            Content = null
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock)
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem();
        result.FirstError.Code.ShouldContain("HttpError");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "Should return failure when API response content is null")]
    public async Task ExecuteAsync_ShouldReturnFailure_WhenContentIsNull()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = null,
            StatusCode = System.Net.HttpStatusCode.OK
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock)
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.DeserializationFailed");
        result.FirstError.Description.ShouldContain("deserialization failure");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "Should retry once and return success when the first response has null content but the retry succeeds")]
    public async Task ExecuteAsync_ShouldRetryOnceAndSucceed_WhenFirstResponseHasNullContentButRetrySucceeds()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const string expectedData = "test data";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var getRequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
        var nullContentResponse = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = null,
            StatusCode = System.Net.HttpStatusCode.OK,
            RequestMessage = getRequestMessage
        };
        var successResponse = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = expectedData,
            StatusCode = System.Net.HttpStatusCode.OK,
            RequestMessage = getRequestMessage
        };

        var callCount = 0;
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(_ =>
        {
            callCount++;
            return Task.FromResult<IApiResponse<string>>(callCount == 1 ? nullContentResponse : successResponse);
        });

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        callCount.ShouldBe(2);
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(expectedData);
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Warning);
    }

    [Fact(DisplayName = "Should retry once and still fail when both responses have null content")]
    public async Task ExecuteAsync_ShouldRetryOnceAndFail_WhenBothResponsesHaveNullContent()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var getRequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
        var nullContentResponse = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = null,
            StatusCode = System.Net.HttpStatusCode.OK,
            RequestMessage = getRequestMessage
        };

        var callCount = 0;
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(_ =>
        {
            callCount++;
            return Task.FromResult<IApiResponse<string>>(nullContentResponse);
        });

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        callCount.ShouldBe(2);
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.DeserializationFailed");
    }

    [Fact(DisplayName = "Should not retry and should fail immediately when a non-GET call returns a success status with null content")]
    public async Task ExecuteAsync_ShouldNotRetryAndShouldFailImmediately_WhenNonGetCallHasNullContent()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "CreateData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var postRequestMessage = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/data");
        var nullContentResponse = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = null,
            StatusCode = System.Net.HttpStatusCode.OK,
            RequestMessage = postRequestMessage
        };

        var callCount = 0;
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(_ =>
        {
            callCount++;
            return Task.FromResult<IApiResponse<string>>(nullContentResponse);
        });

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert - a POST that already succeeded server-side must not be re-sent just because the
        // response body was truncated; retrying could create a duplicate resource.
        callCount.ShouldBe(1);
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.DeserializationFailed");
        _logger.Collector.GetSnapshot().ShouldNotContain(l => l.Level == LogLevel.Warning);
    }

    [Fact(DisplayName = "Should handle ApiException gracefully")]
    public async Task ExecuteAsync_ShouldHandleApiException_AndReturnFailure()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(75);
        var cancellationToken = TestContext.Current.CancellationToken;

        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
        using var responseMessage = new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Error")
        };
        var apiException = await ApiException.Create(
            requestMessage,
            HttpMethod.Get,
            responseMessage,
            new RefitSettings()
        );

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => throw apiException
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldContain("Exception");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "Should handle HttpRequestException gracefully")]
    public async Task ExecuteAsync_ShouldHandleHttpRequestException_AndReturnFailure()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(120);
        var cancellationToken = TestContext.Current.CancellationToken;

        var httpException = new HttpRequestException("Connection timeout");
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => throw httpException
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Description.ShouldContain("Connection timeout");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "Should handle operation cancellation by caller")]
    public async Task ExecuteAsync_ShouldHandleOperationCancellation_WhenCallerCancels()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(10);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var cancellationToken = cts.Token;

        var taskCanceledException = new TaskCanceledException("Operation canceled", null, cancellationToken);
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => throw taskCanceledException
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldContain("Cancelled");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Warning);
    }

    [Fact(DisplayName = "Should handle timeout cancellation")]
    public async Task ExecuteAsync_ShouldHandleTimeoutCancellation_WhenTimeoutOccurs()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(5000);
        var cancellationToken = TestContext.Current.CancellationToken;

        var timeoutException = new TaskCanceledException("Timeout");
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => throw timeoutException
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldContain("Exception");
    }

    [Fact(DisplayName = "Should handle generic Exception gracefully")]
    public async Task ExecuteAsync_ShouldHandleGenericException_AndReturnFailure()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var generalException = new InvalidOperationException("Invalid state");
        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => throw generalException
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Description.ShouldContain("Invalid state");
    }

    [Fact(DisplayName = "Should propagate cancellation token to API call")]
    public async Task ExecuteAsync_ShouldPropagateCancellationToken_ToApiCall()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        CancellationToken? capturedToken = null;
        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = "data",
            StatusCode = System.Net.HttpStatusCode.OK
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            ct =>
            {
                capturedToken = ct;
                return Task.FromResult<IApiResponse<string>>(apiResponseMock);
            }
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        capturedToken.ShouldBe(cancellationToken);
    }

    [Theory(DisplayName = "Should handle various HTTP status codes as failure")]
    [InlineData(400, TestDisplayName = "400 Bad Request")]
    [InlineData(403, TestDisplayName = "403 Forbidden")]
    [InlineData(500, TestDisplayName = "500 Internal Server Error")]
    [InlineData(502, TestDisplayName = "502 Bad Gateway")]
    [InlineData(503, TestDisplayName = "503 Service Unavailable")]
    public async Task ExecuteAsync_ShouldHandleVariousHttpStatusCodes_AsFailure(int statusCode)
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(100);
        var cancellationToken = TestContext.Current.CancellationToken;

        var httpStatusCode = (System.Net.HttpStatusCode)statusCode;
        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = httpStatusCode,
            Content = null
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock)
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.HttpError");
        result.FirstError.Description.ShouldBe("An unexpected error occurred. Please try again.");
    }

    [Fact(DisplayName = "Should return NotFound error for 404 response")]
    public async Task ExecuteAsync_ShouldReturnNotFoundError_For404()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.NotFound,
            Content = null
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await _executor.ExecuteAsync(
            apiName, operationName,
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock),
            cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.NotFound");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Fact(DisplayName = "Should return a session-expired Unauthorized error and redirect to logout for a 401 response")]
    public async Task ExecuteAsync_ShouldReturnUnauthorizedErrorAndRedirectToLogout_For401()
    {
        // Arrange - BearerTokenHandler already attempted a silent token refresh before this
        // response reached ApiExecutor, so a surviving 401 means the session is truly dead.
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var cancellationToken = TestContext.Current.CancellationToken;

        using var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Unauthorized,
            Content = null
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await _executor.ExecuteAsync(
            apiName, operationName,
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock),
            cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.Unauthorized");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Description.ShouldContain("session has expired");
        _navigationManager.Uri.ShouldEndWith("/account/logout");
    }

    [Fact(DisplayName = "Should return a session-expired Unauthorized error and redirect to logout for a non-generic 401 response")]
    public async Task ExecuteAsync_NonGeneric_ShouldReturnUnauthorizedErrorAndRedirectToLogout_For401()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var cancellationToken = TestContext.Current.CancellationToken;

        using var apiResponseMock = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Unauthorized
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await _executor.ExecuteAsync(
            apiName, operationName,
            _ => Task.FromResult<IApiResponse>(apiResponseMock),
            cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.Unauthorized");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        _navigationManager.Uri.ShouldEndWith("/account/logout");
    }

    [Fact(DisplayName = "Should surface the FastEndpoints error body message for a 409 conflict response")]
    public async Task ExecuteAsync_ShouldSurfaceConflictDetail_For409Response()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        const string expectedMessage = "A title sponsor has already been added to this tournament.";
        var cancellationToken = TestContext.Current.CancellationToken;

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/data");
        using var responseMessage = new HttpResponseMessage(System.Net.HttpStatusCode.Conflict)
        {
            Content = new StringContent(
                "{\"status\":409,\"title\":\"Conflict\",\"errors\":[{\"name\":\"generalErrors\",\"reason\":\"" + expectedMessage + "\"}]}")
        };
        var apiException = await ApiException.Create(requestMessage, HttpMethod.Post, responseMessage, new RefitSettings());

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Conflict,
            Error = apiException,
            Content = null
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await _executor.ExecuteAsync(
            apiName, operationName,
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock),
            cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Conflict);
        result.FirstError.Description.ShouldBe(expectedMessage);
    }

    [Fact(DisplayName = "Should surface the FastEndpoints error body message for a 422 validation response")]
    public async Task ExecuteAsync_ShouldSurfaceValidationDetail_For422Response()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        const string expectedMessage = "Sponsorship amount must be greater than zero.";
        var cancellationToken = TestContext.Current.CancellationToken;

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/data");
        using var responseMessage = new HttpResponseMessage(System.Net.HttpStatusCode.UnprocessableEntity);
        responseMessage.Content = new StringContent(
            "{\"status\":422,\"title\":\"Bad Request\",\"errors\":[{\"name\":\"sponsorshipAmount\",\"reason\":\"" + expectedMessage + "\"}]}");
        var apiException = await ApiException.Create(requestMessage, HttpMethod.Post, responseMessage, new RefitSettings());

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.UnprocessableEntity,
            Error = apiException,
            Content = null
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await _executor.ExecuteAsync(
            apiName, operationName,
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock),
            cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Validation);
        result.FirstError.Description.ShouldBe(expectedMessage);
    }

    private async Task<ErrorOr.Error> ExecuteWithErrorBodyAsync(
        System.Net.HttpStatusCode status, string body, TimeSpan? retryAfter = null)
    {
        const long startTimestamp = 1000;
        var cancellationToken = TestContext.Current.CancellationToken;

        using var requestMessage = new HttpRequestMessage(HttpMethod.Put, "https://api.example.com/data");
        using var responseMessage = new HttpResponseMessage(status) { Content = new StringContent(body) };
        responseMessage.Headers.RetryAfter = retryAfter is { } delta ? new System.Net.Http.Headers.RetryConditionHeaderValue(delta) : null;
        var apiException = await ApiException.Create(requestMessage, HttpMethod.Put, responseMessage, new RefitSettings());

        var apiResponse = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = status,
            Error = apiException,
            Content = null
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        var result = await _executor.ExecuteAsync(
            "TestApi", "Save",
            _ => Task.FromResult<IApiResponse<string>>(apiResponse),
            cancellationToken);

        result.IsError.ShouldBeTrue();
        return result.FirstError;
    }

    [Fact(DisplayName = "Should return the coded Forbidden error for a 403 carrying the recent-code problem code, and keep its detail")]
    public async Task ExecuteAsync_ShouldReturnCodedForbidden_ForTheRecentCodeProblem()
    {
        // Arrange
        const string body = "{\"status\":403,\"title\":\"Forbidden\",\"detail\":\"This action needs a recent two-factor code.\",\"code\":\"Security.RecentTwoFactorCodeRequired\"}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.Forbidden, body);

        // Assert
        error.Type.ShouldBe(ErrorOr.ErrorType.Forbidden);
        error.Code.ShouldBe("Security.RecentTwoFactorCodeRequired");
        error.Description.ShouldBe("This action needs a recent two-factor code.");
        error.IsRecentCodeRequired.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should give the coded Forbidden error a default message when the body has no detail")]
    public async Task ExecuteAsync_ShouldDefaultTheDetail_ForTheRecentCodeProblem()
    {
        // Arrange
        const string body = "{\"status\":403,\"code\":\"Security.RecentTwoFactorCodeRequired\"}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.Forbidden, body);

        // Assert
        error.IsRecentCodeRequired.ShouldBeTrue();
        error.Description.ShouldBe("This action needs a recent two-factor code.");
    }

    [Theory(DisplayName = "Should treat a 403 without the recent-code problem code as any other refusal")]
    [InlineData("{\"status\":403,\"title\":\"Forbidden\"}", TestDisplayName = "No code")]
    [InlineData("{\"status\":403,\"code\":\"Something.Else\"}", TestDisplayName = "Another code")]
    [InlineData("not json", TestDisplayName = "Not JSON")]
    [InlineData("", TestDisplayName = "Empty body")]
    public async Task ExecuteAsync_ShouldNotOpenThePrompt_ForAnotherForbidden(string body)
    {
        // Arrange & Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.Forbidden, body);

        // Assert
        error.IsRecentCodeRequired.ShouldBeFalse();
        error.Type.ShouldNotBe(ErrorOr.ErrorType.Forbidden);
        error.Code.ShouldBe("TestApi.Save.HttpError");
    }

    [Theory(DisplayName = "Should mark a plain 403, and only a 403, as a permission refusal")]
    [InlineData(System.Net.HttpStatusCode.Forbidden, true, TestDisplayName = "403")]
    [InlineData(System.Net.HttpStatusCode.InternalServerError, false, TestDisplayName = "500")]
    public async Task ExecuteAsync_ShouldMarkPermissionRefusal(System.Net.HttpStatusCode status, bool expected)
    {
        // Arrange & Act
        var error = await ExecuteWithErrorBodyAsync(status, "{}");

        // Assert
        error.IsPermissionRefusal.ShouldBe(expected);
    }

    [Fact(DisplayName = "Should return a TooManyRequests failure for a 429 response")]
    public async Task ExecuteAsync_ShouldReturnTooManyRequests_For429()
    {
        // Arrange
        const string body = "{\"status\":429,\"title\":\"Too Many Requests\"}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.TooManyRequests, body);

        // Assert
        error.Type.ShouldBe(ErrorOr.ErrorType.Failure);
        error.Code.ShouldBe("TestApi.Save.TooManyRequests");
        error.Description.ShouldBe("Too many tries. Wait a moment and try again.");
        error.IsTooManyRequests.ShouldBeTrue();
    }

    [Theory(DisplayName = "Should tell a 429 response's caller the wait the API names")]
    [InlineData(60, "Too many tries. Try again in 1 minute.", TestDisplayName = "One minute")]
    [InlineData(45, "Too many tries. Try again in 45 seconds.", TestDisplayName = "45 seconds")]
    public async Task ExecuteAsync_ShouldNameTheRetryAfterWait_For429(int seconds, string expected)
    {
        // Arrange
        const string body = "{\"status\":429,\"title\":\"Too Many Requests\"}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(
            System.Net.HttpStatusCode.TooManyRequests, body, TimeSpan.FromSeconds(seconds));

        // Assert
        error.Description.ShouldBe(expected);
        error.IsTooManyRequests.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should keep the named errors of a 422 response in the error metadata and still flatten the description")]
    public async Task ExecuteAsync_ShouldKeepNamedErrors_For422Response()
    {
        // Arrange
        const string body = "{\"status\":422,\"errors\":[{\"name\":\"series.Stages[2]\",\"reason\":\"Stage 3: needs a count.\"},{\"name\":\"series.Finale.Date\",\"reason\":\"Finale is too early.\"}]}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.UnprocessableEntity, body);

        // Assert
        error.Type.ShouldBe(ErrorOr.ErrorType.Validation);
        error.Description.ShouldBe("Stage 3: needs a count. Finale is too early.");
        error.GetFieldErrors().ShouldBe(
        [
            new ApiFieldError("series.Stages[2]", "Stage 3: needs a count."),
            new ApiFieldError("series.Finale.Date", "Finale is too early."),
        ]);
    }

    [Fact(DisplayName = "Should keep the named errors of a 409 response in the error metadata")]
    public async Task ExecuteAsync_ShouldKeepNamedErrors_For409Response()
    {
        // Arrange
        const string body = "{\"status\":409,\"errors\":[{\"name\":\"series.Stages[0]\",\"reason\":\"Already in another Series.\"}]}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.Conflict, body);

        // Assert
        error.Type.ShouldBe(ErrorOr.ErrorType.Conflict);
        error.GetFieldErrors().ShouldBe([new ApiFieldError("series.Stages[0]", "Already in another Series.")]);
    }

    [Fact(DisplayName = "Should skip errors with a blank name from the metadata but keep their reason in the description")]
    public async Task ExecuteAsync_ShouldSkipUnnamedErrors_InMetadata()
    {
        // Arrange
        const string body = "{\"status\":422,\"errors\":[{\"name\":\"\",\"reason\":\"General problem.\"},{\"name\":\"name\",\"reason\":\"Name is required.\"}]}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.UnprocessableEntity, body);

        // Assert
        error.Description.ShouldBe("General problem. Name is required.");
        error.GetFieldErrors().ShouldBe([new ApiFieldError("name", "Name is required.")]);
    }

    [Fact(DisplayName = "Should leave the error metadata empty when the response has only a detail message")]
    public async Task ExecuteAsync_ShouldLeaveMetadataEmpty_WhenThereAreNoNamedErrors()
    {
        // Arrange
        const string body = "{\"status\":409,\"detail\":\"This Series is locked.\"}";

        // Act
        var error = await ExecuteWithErrorBodyAsync(System.Net.HttpStatusCode.Conflict, body);

        // Assert
        error.Description.ShouldBe("This Series is locked.");
        error.Metadata.ShouldBeNull();
        error.GetFieldErrors().ShouldBeEmpty();
    }

    [Fact(DisplayName = "GetFieldErrors should return an empty list for an error with no field error metadata")]
    public void GetFieldErrors_ShouldReturnEmpty_WhenMetadataIsMissingOrOfAnotherType()
    {
        // Arrange
        var plain = ErrorOr.Error.Validation("a", "b");
        var wrongType = ErrorOr.Error.Validation("a", "b", new Dictionary<string, object> { [ApiFieldErrorExtensions.MetadataKey] = "not a list" });

        // Act & Assert
        plain.GetFieldErrors().ShouldBeEmpty();
        wrongType.GetFieldErrors().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should record stopwatch timestamp at start")]
    public async Task ExecuteAsync_ShouldRecordStartTimestamp_AtBeginning()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 5000;
        var duration = TimeSpan.FromMilliseconds(42);
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = "data",
            StatusCode = System.Net.HttpStatusCode.OK
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock)
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        _stopwatchProviderMock.Verify(s => s.GetTimestamp(), Times.Once);
        _stopwatchProviderMock.Verify(s => s.GetElapsedTime(startTimestamp), Times.Once);
    }

    [Fact(DisplayName = "Should set activity tags, Ok status, and record call and success metrics on success")]
    public async Task ExecuteAsync_ShouldSetActivityTagsAndRecordMetrics_OnSuccess()
    {
        // Arrange — unique apiName so the activity can be identified across parallel tests
        var apiName = $"TestApi_{Guid.NewGuid():N}";
        const string operationName = "GetData";
        const long startTimestamp = 2000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var capturedActivities = new List<Activity>();
        using var activityListener = CreateActivityListener(capturedActivities);
        var longs = new List<(string Name, long Value, IReadOnlyDictionary<string, object?> Tags)>();
        var doubles = new List<(string Name, double Value, IReadOnlyDictionary<string, object?> Tags)>();
        using var meterListener = CreateMeterListener(longs, doubles);

        var responseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = "data",
            StatusCode = System.Net.HttpStatusCode.OK
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        await _executor.ExecuteAsync(apiName, operationName, _ => Task.FromResult<IApiResponse<string>>(responseMock), cancellationToken);

        // Assert — activity tags
        Activity activity;
        lock (capturedActivities)
        {
            activity = capturedActivities.First(a => a.OperationName == $"{apiName}.{operationName}");
        }
        activity.GetTagItem("code.function").ShouldBe(operationName);
        activity.GetTagItem("code.namespace").ShouldBe(apiName);
        activity.GetTagItem(ApiMetricTagNames.ApiName).ShouldBe(apiName);
        activity.GetTagItem(ApiMetricTagNames.OperationName).ShouldBe(operationName);
        activity.GetTagItem("http.status_code").ShouldBe(200);
        activity.Status.ShouldBe(ActivityStatusCode.Ok);

        // Assert — metrics
        longs.Any(m =>
            m.Name == "neba.website.api.calls" &&
            m.Value == 1 &&
            m.Tags[ApiMetricTagNames.ApiName]?.ToString() == apiName &&
            m.Tags[ApiMetricTagNames.OperationName]?.ToString() == operationName).ShouldBeTrue();
        doubles.Any(m =>
            m.Name == "neba.website.api.duration" &&
            m.Tags[ApiMetricTagNames.ApiName]?.ToString() == apiName &&
            m.Tags[ApiMetricTagNames.OperationName]?.ToString() == operationName &&
            m.Tags[ApiMetricTagNames.ResultStatus]?.ToString() == "success").ShouldBeTrue();
    }

    [Fact(DisplayName = "Should set error activity tags and record error metric on null content")]
    public async Task ExecuteAsync_ShouldSetErrorTagsAndRecordMetric_OnNullContent()
    {
        // Arrange
        var apiName = $"TestApi_{Guid.NewGuid():N}";
        const string operationName = "GetData";
        const long startTimestamp = 2000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var capturedActivities = new List<Activity>();
        using var activityListener = CreateActivityListener(capturedActivities);
        var longs = new List<(string Name, long Value, IReadOnlyDictionary<string, object?> Tags)>();
        var doubles = new List<(string Name, double Value, IReadOnlyDictionary<string, object?> Tags)>();
        using var meterListener = CreateMeterListener(longs, doubles);

        var responseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = null,
            StatusCode = System.Net.HttpStatusCode.OK
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        await _executor.ExecuteAsync(apiName, operationName, _ => Task.FromResult<IApiResponse<string>>(responseMock), cancellationToken);

        // Assert — activity tags
        Activity activity;
        lock (capturedActivities)
        {
            activity = capturedActivities.First(a => a.OperationName == $"{apiName}.{operationName}");
        }
        activity.GetTagItem("error.type").ShouldBe("DeserializationFailed");
        activity.GetTagItem("error.message").ShouldNotBeNull();
        activity.Status.ShouldBe(ActivityStatusCode.Error);

        // Assert — metric
        longs.Any(m =>
            m.Name == "neba.website.api.errors" &&
            m.Value == 1 &&
            m.Tags[ApiMetricTagNames.ApiName]?.ToString() == apiName &&
            m.Tags[ApiMetricTagNames.OperationName]?.ToString() == operationName).ShouldBeTrue();
    }

    [Fact(DisplayName = "Should record error metric on HTTP error response")]
    public async Task ExecuteAsync_ShouldRecordErrorMetric_OnHttpError()
    {
        // Arrange
        var apiName = $"TestApi_{Guid.NewGuid():N}";
        const string operationName = "GetData";
        const long startTimestamp = 2000;
        var duration = TimeSpan.FromMilliseconds(100);
        var cancellationToken = TestContext.Current.CancellationToken;

        var longs = new List<(string Name, long Value, IReadOnlyDictionary<string, object?> Tags)>();
        var doubles = new List<(string Name, double Value, IReadOnlyDictionary<string, object?> Tags)>();
        using var meterListener = CreateMeterListener(longs, doubles);

        var responseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.BadRequest,
            Content = null
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        await _executor.ExecuteAsync(apiName, operationName, _ => Task.FromResult<IApiResponse<string>>(responseMock), cancellationToken);

        // Assert — metric
        longs.Any(m =>
            m.Name == "neba.website.api.errors" &&
            m.Value == 1 &&
            m.Tags[ApiMetricTagNames.ApiName]?.ToString() == apiName &&
            m.Tags[ApiMetricTagNames.OperationName]?.ToString() == operationName).ShouldBeTrue();
    }

    [Fact(DisplayName = "Should set error activity status and record error metric on cancellation")]
    public async Task ExecuteAsync_ShouldSetErrorStatusAndRecordMetric_OnCancellation()
    {
        // Arrange
        var apiName = $"TestApi_{Guid.NewGuid():N}";
        const string operationName = "GetData";
        const long startTimestamp = 2000;
        var duration = TimeSpan.FromMilliseconds(10);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var cancellationToken = cts.Token;

        var capturedActivities = new List<Activity>();
        using var activityListener = CreateActivityListener(capturedActivities);
        var longs = new List<(string Name, long Value, IReadOnlyDictionary<string, object?> Tags)>();
        var doubles = new List<(string Name, double Value, IReadOnlyDictionary<string, object?> Tags)>();
        using var meterListener = CreateMeterListener(longs, doubles);

        var taskCanceledException = new TaskCanceledException("Operation canceled", null, cancellationToken);

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        await _executor.ExecuteAsync<string>(apiName, operationName, _ => throw taskCanceledException, cancellationToken);

        // Assert — activity status
        Activity activity;
        lock (capturedActivities)
        {
            activity = capturedActivities.First(a => a.OperationName == $"{apiName}.{operationName}");
        }
        activity.Status.ShouldBe(ActivityStatusCode.Error);

        // Assert — metric
        longs.Any(m =>
            m.Name == "neba.website.api.errors" &&
            m.Value == 1 &&
            m.Tags[ApiMetricTagNames.ApiName]?.ToString() == apiName &&
            m.Tags[ApiMetricTagNames.OperationName]?.ToString() == operationName).ShouldBeTrue();
    }

    [Fact(DisplayName = "Should set error activity tags including http status code tag on ApiException")]
    public async Task ExecuteAsync_ShouldSetErrorTagsIncludingHttpStatusCode_OnApiException()
    {
        // Arrange
        var apiName = $"TestApi_{Guid.NewGuid():N}";
        const string operationName = "GetData";
        const long startTimestamp = 2000;
        var duration = TimeSpan.FromMilliseconds(75);
        var cancellationToken = TestContext.Current.CancellationToken;

        var capturedActivities = new List<Activity>();
        using var activityListener = CreateActivityListener(capturedActivities);
        var longs = new List<(string Name, long Value, IReadOnlyDictionary<string, object?> Tags)>();
        var doubles = new List<(string Name, double Value, IReadOnlyDictionary<string, object?> Tags)>();
        using var meterListener = CreateMeterListener(longs, doubles);

        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
        using var responseMessage = new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Error")
        };
        var apiException = await ApiException.Create(requestMessage, HttpMethod.Get, responseMessage, new RefitSettings());

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        await _executor.ExecuteAsync<string>(apiName, operationName, _ => throw apiException, cancellationToken);

        // Assert — activity tags
        Activity activity;
        lock (capturedActivities)
        {
            activity = capturedActivities.First(a => a.OperationName == $"{apiName}.{operationName}");
        }
        activity.GetTagItem("error.type").ShouldBe(typeof(ApiException).FullName);
        activity.GetTagItem("error.message").ShouldNotBeNull();
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.GetTagItem(ApiMetricTagNames.HttpStatusCode).ShouldBe(500);

        // Assert — metric
        longs.Any(m =>
            m.Name == "neba.website.api.errors" &&
            m.Value == 1 &&
            m.Tags[ApiMetricTagNames.ApiName]?.ToString() == apiName &&
            m.Tags[ApiMetricTagNames.OperationName]?.ToString() == operationName).ShouldBeTrue();
    }

    [Fact(DisplayName = "Should not set http status code activity tag on exception without status code")]
    public async Task ExecuteAsync_ShouldNotSetHttpStatusCodeTag_OnExceptionWithoutStatusCode()
    {
        // Arrange
        var apiName = $"TestApi_{Guid.NewGuid():N}";
        const string operationName = "GetData";
        const long startTimestamp = 2000;
        var duration = TimeSpan.FromMilliseconds(120);
        var cancellationToken = TestContext.Current.CancellationToken;

        var capturedActivities = new List<Activity>();
        using var activityListener = CreateActivityListener(capturedActivities);

        var httpException = new HttpRequestException("Connection timeout");

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        await _executor.ExecuteAsync<string>(apiName, operationName, _ => throw httpException, cancellationToken);

        // Assert
        Activity activity;
        lock (capturedActivities)
        {
            activity = capturedActivities.First(a => a.OperationName == $"{apiName}.{operationName}");
        }
        activity.GetTagItem(ApiMetricTagNames.HttpStatusCode).ShouldBeNull();
    }

    [Fact(DisplayName = "Should use default cancellation token when not provided")]
    public async Task ExecuteAsync_ShouldUseDefaultCancellationToken_WhenNotProvided()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "GetData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);

        var apiResponseMock = new StubApiResponse<string>
        {
            IsSuccessStatusCode = true,
            Content = "data",
            StatusCode = System.Net.HttpStatusCode.OK
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse<string>>>(
            _ => Task.FromResult<IApiResponse<string>>(apiResponseMock)
        );

        _stopwatchProviderMock
            .Setup(s => s.GetTimestamp())
            .Returns(startTimestamp);
        _stopwatchProviderMock
            .Setup(s => s.GetElapsedTime(startTimestamp))
            .Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should return success result when non-generic API call succeeds")]
    public async Task ExecuteAsync_NonGeneric_ShouldReturnSuccess_WhenApiCallSucceeds()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse>>(
            _ => Task.FromResult<IApiResponse>(apiResponseMock)
        );

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(ErrorOr.Result.Success);
    }

    [Fact(DisplayName = "Should return failure when non-generic API response is not success")]
    public async Task ExecuteAsync_NonGeneric_ShouldReturnFailure_WhenApiResponseNotSuccess()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(100);
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Forbidden
        };

        var apiCall = new Func<CancellationToken, Task<IApiResponse>>(
            _ => Task.FromResult<IApiResponse>(apiResponseMock)
        );

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldContain("HttpError");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "Should return NotFound error for non-generic 404 response")]
    public async Task ExecuteAsync_NonGeneric_ShouldReturnNotFoundError_For404()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var cancellationToken = TestContext.Current.CancellationToken;

        var apiResponseMock = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.NotFound
        };

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await _executor.ExecuteAsync(
            apiName, operationName,
            _ => Task.FromResult<IApiResponse>(apiResponseMock),
            cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe($"{apiName}.{operationName}.NotFound");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Fact(DisplayName = "Should handle ApiException gracefully on non-generic overload")]
    public async Task ExecuteAsync_NonGeneric_ShouldHandleApiException_AndReturnFailure()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(75);
        var cancellationToken = TestContext.Current.CancellationToken;

        using var requestMessage = new HttpRequestMessage(HttpMethod.Delete, "https://api.example.com/data");
        using var responseMessage = new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Error")
        };
        var apiException = await ApiException.Create(
            requestMessage,
            HttpMethod.Delete,
            responseMessage,
            new RefitSettings()
        );

        var apiCall = new Func<CancellationToken, Task<IApiResponse>>(
            _ => throw apiException
        );

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldContain("Exception");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "Should handle operation cancellation by caller on non-generic overload")]
    public async Task ExecuteAsync_NonGeneric_ShouldHandleOperationCancellation_WhenCallerCancels()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(10);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var cancellationToken = cts.Token;

        var taskCanceledException = new TaskCanceledException("Operation canceled", null, cancellationToken);
        var apiCall = new Func<CancellationToken, Task<IApiResponse>>(
            _ => throw taskCanceledException
        );

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldContain("Cancelled");
        _logger.Collector.GetSnapshot().ShouldContain(l => l.Level == LogLevel.Warning);
    }

    [Fact(DisplayName = "Should handle generic Exception gracefully on non-generic overload")]
    public async Task ExecuteAsync_NonGeneric_ShouldHandleGenericException_AndReturnFailure()
    {
        // Arrange
        const string apiName = "TestApi";
        const string operationName = "DeleteData";
        const long startTimestamp = 1000;
        var duration = TimeSpan.FromMilliseconds(50);
        var cancellationToken = TestContext.Current.CancellationToken;

        var generalException = new InvalidOperationException("Invalid state");
        var apiCall = new Func<CancellationToken, Task<IApiResponse>>(
            _ => throw generalException
        );

        _stopwatchProviderMock.Setup(s => s.GetTimestamp()).Returns(startTimestamp);
        _stopwatchProviderMock.Setup(s => s.GetElapsedTime(startTimestamp)).Returns(duration);

        // Act
        var result = await _executor.ExecuteAsync(apiName, operationName, apiCall, cancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Description.ShouldContain("Invalid state");
    }

    private static ActivityListener CreateActivityListener(List<Activity> captured)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Neba.Website.Server",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a =>
            {
                lock (captured)
                {
                    captured.Add(a);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    private static MeterListener CreateMeterListener(
        List<(string Name, long Value, IReadOnlyDictionary<string, object?> Tags)> longs,
        List<(string Name, double Value, IReadOnlyDictionary<string, object?> Tags)> doubles)
    {
        var listener = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Name == "Neba.Website.Api")
                {
                    l.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
        {
            var entry = (instrument.Name, value, (IReadOnlyDictionary<string, object?>)tags.ToArray().ToDictionary(t => t.Key, t => t.Value));
            lock (longs)
            {
                longs.Add(entry);
            }
        });
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) =>
        {
            var entry = (instrument.Name, value, (IReadOnlyDictionary<string, object?>)tags.ToArray().ToDictionary(t => t.Key, t => t.Value));
            lock (doubles)
            {
                doubles.Add(entry);
            }
        });
        listener.Start();
        return listener;
    }
}