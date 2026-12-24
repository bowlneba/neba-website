using ErrorOr;
using FastEndpoints;

using Neba.Api.Features.Fines.DeleteFine;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.DeleteFine;

[UnitTest]
[Component("Fines")]
public sealed class DeleteFineEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<DeleteFineCommand, Deleted>> _handler = new(MockBehavior.Strict);
    private DeleteFineCommand? _sent;

    private async Task<DeleteFineEndpoint> SendAsync(ErrorOr<Deleted> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<DeleteFineCommand>(), ct))
            .Callback<DeleteFineCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<DeleteFineEndpoint>(_handler.Object);

        await endpoint.HandleAsync(DeleteFineRequestFactory.Create(), ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 204")]
    public async Task HandleAsync_ShouldMapRequest_WhenSuccessful()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(Result.Deleted);

        // Assert
        _sent.ShouldNotBeNull();
        _sent.FineId.ShouldBe(new BowlerFineId(DeleteFineRequestFactory.ValidId));
        _sent.Version.ShouldBe(DeleteFineRequestFactory.ValidVersion);
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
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
}
