using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SetTournamentOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class SetTournamentOilPatternEndpointTests
{
    private const string ValidTournamentId = "01000000000000000000000001";
    private static readonly DateTimeOffset RevealAt = new(2027, 1, 15, 23, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "HandleAsync maps the request to the command and returns 204")]
    public async Task HandleAsync_ShouldMapRequestAndReturn204()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        SetTournamentOilPatternCommand? captured = null;
        var handler = new Mock<NebaMessaging.ICommandHandler<SetTournamentOilPatternCommand, Updated>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<SetTournamentOilPatternCommand>(), ct))
            .Callback<SetTournamentOilPatternCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<SetTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetTournamentOilPatternRequestFactory.Create(revealDateTime: RevealAt), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(new TournamentId(ValidTournamentId));
        captured.OilPatternId.ShouldBe(new OilPatternId(SetTournamentOilPatternRequestFactory.ValidOilPatternId));
        captured.RevealDateTime.ShouldBe(RevealAt);
    }

    [Fact(DisplayName = "HandleAsync returns 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFoundError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.ICommandHandler<SetTournamentOilPatternCommand, Updated>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<SetTournamentOilPatternCommand>(), ct))
            .ReturnsAsync(TournamentErrors.TournamentNotFound(new TournamentId(ValidTournamentId)));
        var endpoint = Factory.Create<SetTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetTournamentOilPatternRequestFactory.Create(revealDateTime: RevealAt), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync returns 409 when the pattern is not in the library")]
    public async Task HandleAsync_ShouldReturn409_WhenConflictError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.ICommandHandler<SetTournamentOilPatternCommand, Updated>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<SetTournamentOilPatternCommand>(), ct))
            .ReturnsAsync(TournamentErrors.OilPatternNotFound(OilPatternId.New()));
        var endpoint = Factory.Create<SetTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetTournamentOilPatternRequestFactory.Create(revealDateTime: RevealAt), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "HandleAsync returns 422 when the aggregate refuses the pattern")]
    public async Task HandleAsync_ShouldReturn422_WhenValidationError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.ICommandHandler<SetTournamentOilPatternCommand, Updated>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<SetTournamentOilPatternCommand>(), ct))
            .ReturnsAsync(TournamentOilPatternErrors.NoTournamentRoundsSpecified());
        var endpoint = Factory.Create<SetTournamentOilPatternEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetTournamentOilPatternRequestFactory.Create(revealDateTime: RevealAt), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}
