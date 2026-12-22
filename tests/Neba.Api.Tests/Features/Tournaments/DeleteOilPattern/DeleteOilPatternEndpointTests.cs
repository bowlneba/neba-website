using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.DeleteOilPattern;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.DeleteOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteOilPatternEndpointTests
{
    private const string Id = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E";

    private static async Task<DeleteOilPatternEndpoint> SendAsync(ErrorOr<Deleted> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.ICommandHandler<DeleteOilPatternCommand, Deleted>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(new DeleteOilPatternCommand { OilPatternId = new OilPatternId(Id) }, ct))
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<DeleteOilPatternEndpoint>(handler.Object);

        await endpoint.HandleAsync(new DeleteOilPatternRequest { OilPatternId = Id }, ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should return 204 when the pattern is deleted")]
    public async Task HandleAsync_ShouldReturn204_WhenDeleted()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(Result.Deleted);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Fact(DisplayName = "HandleAsync should return 409 when tournaments use the pattern")]
    public async Task HandleAsync_ShouldReturn409_WhenPatternIsUsed()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(OilPatternErrors.InUse(["Spring Classic"]));

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }
}
