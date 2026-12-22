using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;
using Neba.TestFactory.Attributes;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.RemoveTournamentOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class RemoveTournamentOilPatternEndpointTests
{
    private const string ValidTournamentId = "01000000000000000000000001";

    [Fact(DisplayName = "HandleAsync maps the request to the command and returns 204")]
    public async Task HandleAsync_ShouldMapRequestAndReturn204()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        RemoveTournamentOilPatternCommand? captured = null;
        var handler = new Mock<NebaMessaging.ICommandHandler<RemoveTournamentOilPatternCommand, Deleted>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<RemoveTournamentOilPatternCommand>(), ct))
            .Callback<RemoveTournamentOilPatternCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result.Deleted);
        var endpoint = Factory.Create<RemoveTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new RemoveTournamentOilPatternRequest { Id = ValidTournamentId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(new TournamentId(ValidTournamentId));
    }

    [Fact(DisplayName = "HandleAsync returns 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFoundError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.ICommandHandler<RemoveTournamentOilPatternCommand, Deleted>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<RemoveTournamentOilPatternCommand>(), ct))
            .ReturnsAsync(TournamentErrors.TournamentNotFound(new TournamentId(ValidTournamentId)));
        var endpoint = Factory.Create<RemoveTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new RemoveTournamentOilPatternRequest { Id = ValidTournamentId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync returns 409 while another write holds the tournament's lock")]
    public async Task HandleAsync_ShouldReturn409_WhenBusy()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.ICommandHandler<RemoveTournamentOilPatternCommand, Deleted>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<RemoveTournamentOilPatternCommand>(), ct))
            .ReturnsAsync(TournamentErrors.OilPatternBusy);
        var endpoint = Factory.Create<RemoveTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new RemoveTournamentOilPatternRequest { Id = ValidTournamentId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }
}
