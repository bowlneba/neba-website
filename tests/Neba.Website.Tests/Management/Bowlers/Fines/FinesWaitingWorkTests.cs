using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.GetFineCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.Bowlers.Fines;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Fines;

[UnitTest]
[Component("Website.Management.Fines")]
public sealed class FinesWaitingWorkTests : IDisposable
{
    private readonly Mock<IFinesApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly FinesWaitingWork _source;

    public FinesWaitingWorkTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _source = new FinesWaitingWork(
            new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _responses.Dispose();

    private void Setup(IApiResponse<FineCountsResponse> response)
        => _api.Setup(x => x.GetFineCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

    [Theory(DisplayName = "Home should get one line that opens the unpaid list")]
    [InlineData(1, "unpaid fine", TestDisplayName = "one")]
    [InlineData(3, "unpaid fines", TestDisplayName = "several")]
    public async Task GetAsync_ShouldReturnOneLine(int unpaid, string text)
    {
        // Arrange
        Setup(_responses.Ok(FineCountsResponseFactory.Create(unpaid)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(FinesModule.Module);
        result.Value.Select(line => (line.Count, line.Text, line.Href))
            .ShouldBe([(unpaid, text, "/management/fines?status=Unpaid")]);
    }

    [Fact(DisplayName = "A failed count should be an error, not zero lines")]
    public async Task GetAsync_ShouldReturnError_WhenCountsFail()
    {
        // Arrange
        Setup(_responses.Failed<FineCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }
}