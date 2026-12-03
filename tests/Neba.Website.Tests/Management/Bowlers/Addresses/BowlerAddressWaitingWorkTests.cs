using System.Net;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

[UnitTest]
[Component("Website.Management.BowlerAddresses")]
public sealed class BowlerAddressWaitingWorkTests : IDisposable
{
    private readonly Mock<IBowlersApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly BowlerAddressWaitingWork _source;

    public BowlerAddressWaitingWorkTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _source = new BowlerAddressWaitingWork(
            new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _responses.Dispose();

    [Theory(DisplayName = "Home should get one line for unverified addresses and one for those not sent")]
    [InlineData(1, 1, "bowler address is not verified", "address could not be sent to the software", TestDisplayName = "One of each")]
    [InlineData(2, 0, "bowler addresses are not verified", "addresses could not be sent to the software", TestDisplayName = "Several and none")]
    public async Task GetAsync_ShouldReturnTwoLines_WhenCountsLoad(int unverified, int notSent, string first, string second)
    {
        // Arrange
        Setup(_responses.Ok(BowlerAddressCountsResponseFactory.Create(unverified: unverified, notSent: notSent)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(BowlerAddressesModule.Module);
        result.IsError.ShouldBeFalse();
        result.Value.Select(line => (line.Count, line.Text, line.Href)).ShouldBe(
        [
            (unverified, first, "/management/bowlers/addresses?filter=unverified"),
            (notSent, second, "/management/bowlers/addresses?filter=notSent"),
        ]);
        _api.Verify(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A failed count should be an error, not zero lines")]
    public async Task GetAsync_ShouldReturnError_WhenCountsFail()
    {
        // Arrange
        Setup(_responses.Failed<BowlerAddressCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "Home's cancellation should reach the call")]
    public async Task GetAsync_ShouldPassCancellation_WhenCalled()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var response = _responses.Ok(BowlerAddressCountsResponseFactory.Create());
        CancellationToken received = default;
        _api.Setup(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>()))
            .Callback<CancellationToken>(token => received = token)
            .ReturnsAsync(response);

        // Act
        await _source.GetAsync(source.Token);
        await source.CancelAsync();

        // Assert
        received.IsCancellationRequested.ShouldBeTrue();
    }

    private void Setup(IApiResponse<BowlerAddressCountsResponse> response)
        => _api.Setup(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
}
