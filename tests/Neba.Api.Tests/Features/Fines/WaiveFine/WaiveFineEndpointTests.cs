using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.WaiveFine;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.WaiveFine;

[UnitTest]
[Component("Fines")]
public sealed class WaiveFineEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<WaiveFineCommand, Updated>> _handler = new(MockBehavior.Strict);
    private WaiveFineCommand? _sent;

    private async Task<WaiveFineEndpoint> SendAsync(ErrorOr<Updated> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<WaiveFineCommand>(), ct))
            .Callback<WaiveFineCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<WaiveFineEndpoint>(_handler.Object);

        await endpoint.HandleAsync(WaiveFineRequestFactory.Create(), ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 204")]
    public async Task HandleAsync_ShouldMapRequest_WhenSuccessful()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(Result.Updated);

        // Assert
        _sent.ShouldNotBeNull();
        _sent.FineId.ShouldBe(new BowlerFineId(WaiveFineRequestFactory.ValidId));
        _sent.Version.ShouldBe(WaiveFineRequestFactory.ValidVersion);
        _sent.Reason.ShouldBe(BowlerFineFactory.ValidWaiveReason);
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Fact(DisplayName = "HandleAsync should return 404 for BowlerFineErrors.NotFound")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.NotFound(BowlerFineId.New()));

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 409 for BowlerFineErrors.ConcurrentChange")]
    public async Task HandleAsync_ShouldReturn409_WhenConcurrentChange()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.ConcurrentChange);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "HandleAsync should return 422 for BowlerFineErrors.WaiveReasonRequired")]
    public async Task HandleAsync_ShouldReturn422_WhenWaiveReasonRequired()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.WaiveReasonRequired);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}