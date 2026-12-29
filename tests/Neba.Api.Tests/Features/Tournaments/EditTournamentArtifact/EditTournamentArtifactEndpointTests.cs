using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.EditTournamentArtifact;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.EditTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class EditTournamentArtifactEndpointTests
{
    private static EditTournamentArtifactEndpoint CreateEndpoint(ErrorOr<Updated> result)
    {
        var handler = new Mock<NebaMessaging.ICommandHandler<EditTournamentArtifactCommand, Updated>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<EditTournamentArtifactCommand>(command => command.ArtifactId == new TournamentArtifactId(TournamentArtifactIds.ValidArtifactId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<EditTournamentArtifactEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should answer 204 on success")]
    public async Task HandleAsync_ShouldReturnNoContent_WhenSuccessful()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Updated);

        // Act
        await endpoint.HandleAsync(EditTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData(true, StatusCodes.Status404NotFound, TestDisplayName = "Missing artifact")]
    [InlineData(false, StatusCodes.Status422UnprocessableEntity, TestDisplayName = "Squad of another tournament")]
    public async Task HandleAsync_ShouldMapErrors(bool notFound, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(notFound
            ? TournamentArtifactErrors.NotFound(new TournamentArtifactId(TournamentArtifactIds.ValidArtifactId))
            : TournamentArtifactErrors.SquadNotInTournament);

        // Act
        await endpoint.HandleAsync(EditTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
