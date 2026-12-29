using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.DeleteTournamentArtifact;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.DeleteTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteTournamentArtifactEndpointTests
{
    private static DeleteTournamentArtifactEndpoint CreateEndpoint(ErrorOr<Deleted> result)
    {
        var handler = new Mock<NebaMessaging.ICommandHandler<DeleteTournamentArtifactCommand, Deleted>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<DeleteTournamentArtifactCommand>(command => command.ArtifactId == new TournamentArtifactId(TournamentArtifactIds.ValidArtifactId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<DeleteTournamentArtifactEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should answer 204 on success")]
    public async Task HandleAsync_ShouldReturnNoContent_WhenSuccessful()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Deleted);

        // Act
        await endpoint.HandleAsync(DeleteTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
    }
}
