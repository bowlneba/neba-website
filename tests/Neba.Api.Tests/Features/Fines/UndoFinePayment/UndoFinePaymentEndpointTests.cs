using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.UndoFinePayment;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.UndoFinePayment;

[UnitTest]
[Component("Fines")]
public sealed class UndoFinePaymentEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<UndoFinePaymentCommand, Updated>> _handler = new(MockBehavior.Strict);
    private UndoFinePaymentCommand? _sent;

    private async Task<UndoFinePaymentEndpoint> SendAsync(ErrorOr<Updated> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<UndoFinePaymentCommand>(), ct))
            .Callback<UndoFinePaymentCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<UndoFinePaymentEndpoint>(_handler.Object);

        await endpoint.HandleAsync(UndoFinePaymentRequestFactory.Create(), ct);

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
        _sent.FineId.ShouldBe(new BowlerFineId(UndoFinePaymentRequestFactory.ValidId));
        _sent.Version.ShouldBe(UndoFinePaymentRequestFactory.ValidVersion);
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

    [Fact(DisplayName = "HandleAsync should return 409 for BowlerFineErrors.TournamentComplete")]
    public async Task HandleAsync_ShouldReturn409_WhenTournamentComplete()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.TournamentComplete);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }
}