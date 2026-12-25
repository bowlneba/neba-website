using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SetTournamentSideCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class SetTournamentSideCutsEndpointTests
{
    private static async Task<(int Status, SetTournamentSideCutsCommand? Command)> SendAsync(ErrorOr<Updated> result)
    {
        SetTournamentSideCutsCommand? captured = null;
        var handler = new Mock<NebaMessaging.ICommandHandler<SetTournamentSideCutsCommand, Updated>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<SetTournamentSideCutsCommand>(), It.IsAny<CancellationToken>()))
            .Callback<SetTournamentSideCutsCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(result);
        var endpoint = Factory.Create<SetTournamentSideCutsEndpoint>(handler.Object);

        await endpoint.HandleAsync(SetTournamentSideCutsRequestFactory.Create(), TestContext.Current.CancellationToken);

        return (endpoint.HttpContext.Response.StatusCode, captured);
    }

    [Fact(DisplayName = "HandleAsync maps the request to the command and returns 204")]
    public async Task HandleAsync_ShouldMapRequestAndReturn204()
    {
        // Arrange
        ErrorOr<Updated> success = Result.Updated;

        // Act
        var (status, command) = await SendAsync(success);

        // Assert
        status.ShouldBe(204);
        command.ShouldNotBeNull();
        command.TournamentId.ShouldBe(new TournamentId(SetTournamentSideCutsRequestFactory.ValidTournamentId));
        command.SideCuts.ShouldBe([new(new SideCutId(SideCutResponseFactory.ValidId), 1, 7)]);
    }

    [Theory(DisplayName = "HandleAsync maps each kind of error to its status")]
    [InlineData(ErrorType.NotFound, 404, TestDisplayName = "Not found")]
    [InlineData(ErrorType.Conflict, 409, TestDisplayName = "Conflict")]
    [InlineData(ErrorType.Validation, 422, TestDisplayName = "Validation")]
    public async Task HandleAsync_ShouldMapErrors(ErrorType type, int expected)
    {
        // Arrange
        var error = type switch
        {
            ErrorType.NotFound => TournamentErrors.TournamentNotFound(TournamentId.New()),
            ErrorType.Conflict => TournamentErrors.SideCutsLocked,
            _ => TournamentErrors.SideCutUnknown
        };

        // Act
        var (status, _) = await SendAsync(error);

        // Assert
        status.ShouldBe(expected);
    }
}
