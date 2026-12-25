using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.RecordFinePayment;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.RecordFinePayment;

[UnitTest]
[Component("Fines")]
public sealed class RecordFinePaymentEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<RecordFinePaymentCommand, Updated>> _handler = new(MockBehavior.Strict);
    private RecordFinePaymentCommand? _sent;

    private async Task<RecordFinePaymentEndpoint> SendAsync(ErrorOr<Updated> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<RecordFinePaymentCommand>(), ct))
            .Callback<RecordFinePaymentCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<RecordFinePaymentEndpoint>(_handler.Object);

        await endpoint.HandleAsync(RecordFinePaymentRequestFactory.Create(), ct);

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
        _sent.FineId.ShouldBe(new BowlerFineId(RecordFinePaymentRequestFactory.ValidId));
        _sent.Version.ShouldBe(RecordFinePaymentRequestFactory.ValidVersion);
        _sent.PaidOn.ShouldBe(new DateOnly(2027, 1, 9));
        _sent.TournamentId.ShouldBeNull();
        _sent.SquadId.ShouldBeNull();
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

    [Fact(DisplayName = "HandleAsync should return 422 for BowlerFineErrors.PaidInFuture")]
    public async Task HandleAsync_ShouldReturn422_WhenPaidInFuture()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.PaidInFuture);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}