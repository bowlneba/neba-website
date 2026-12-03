using System.Net;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.ReferenceData;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.ReferenceData;
using Neba.Website.Server.Clock;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.ReferenceData;

[UnitTest]
[Component("Website.ReferenceData")]
public sealed class ReferenceDataServiceTests : IDisposable
{
    private readonly Mock<IReferenceDataApi> _api = new(MockBehavior.Strict);
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly List<IDisposable> _responses = [];
    private readonly ReferenceDataService _service;

    public ReferenceDataServiceTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        var executor = new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance);
        _service = new ReferenceDataService(executor, _api.Object, _cache);
    }

    public void Dispose()
    {
        foreach (var response in _responses)
        {
            response.Dispose();
        }

        _cache.Dispose();
    }

    private StubApiResponse<CollectionResponse<T>> Response<T>(params IReadOnlyCollection<T> items)
    {
        var response = new StubApiResponse<CollectionResponse<T>>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = new CollectionResponse<T> { Items = items },
        };
        _responses.Add(response);
        return response;
    }

    [Fact(DisplayName = "Provinces should come from the API once and then from the cache")]
    public async Task GetCanadianProvincesAsync_ShouldCacheResult()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var response = Response(CanadianProvinceResponseFactory.CreateAll());
        _api.Setup(x => x.ListCanadianProvincesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

        // Act
        var first = await _service.GetCanadianProvincesAsync(ct);
        var second = await _service.GetCanadianProvincesAsync(ct);

        // Assert
        first.Value.Count.ShouldBe(13);
        second.Value.ShouldBe(first.Value);
        _api.Verify(x => x.ListCanadianProvincesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A failed provinces call should return an error and not be cached")]
    public async Task GetCanadianProvincesAsync_ShouldNotCacheError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var response = Response(CanadianProvinceResponseFactory.CreateAll());
        _api.SetupSequence(x => x.ListCanadianProvincesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("unreachable"))
            .ReturnsAsync(response);

        // Act
        var first = await _service.GetCanadianProvincesAsync(ct);
        var second = await _service.GetCanadianProvincesAsync(ct);

        // Assert
        first.IsError.ShouldBeTrue();
        second.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "States and provinces should be cached apart")]
    public async Task GetCanadianProvincesAsync_ShouldNotShareTheStatesCache()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var states = Response<UsStateResponse>(UsStateResponseFactory.Create());
        var provinces = Response<CanadianProvinceResponse>(CanadianProvinceResponseFactory.Create());
        _api.Setup(x => x.ListUsStatesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(states);
        _api.Setup(x => x.ListCanadianProvincesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(provinces);
        await _service.GetUsStatesAsync(ct);

        // Act
        var result = await _service.GetCanadianProvincesAsync(ct);

        // Assert
        result.Value.ShouldHaveSingleItem().Code.ShouldBe("ON");
    }
}
