using FastEndpoints;

using Neba.Api.Features.Fines.GetFineCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.GetFineCounts;

[UnitTest]
[Component("Fines")]
public sealed class GetFineCountsEndpointTests
{
    [Fact(DisplayName = "HandleAsync should return OK with the count")]
    public async Task HandleAsync_ShouldReturnCount()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.IQueryHandler<GetFineCountsQuery, FineCountsDto>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<GetFineCountsQuery>(), ct))
            .ReturnsAsync(FineCountsDtoFactory.Create());
        var endpoint = Factory.Create<GetFineCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        endpoint.Response.Unpaid.ShouldBe(FineCountsDtoFactory.ValidUnpaid);
    }
}
