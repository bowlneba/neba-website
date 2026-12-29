using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.AddTournamentArtifact;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.AddTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class AddTournamentArtifactEndpointTests
{
    private static AddTournamentArtifactEndpoint CreateEndpoint(ErrorOr<TournamentArtifactId> result)
    {
        var handler = new Mock<NebaMessaging.ICommandHandler<AddTournamentArtifactCommand, TournamentArtifactId>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<AddTournamentArtifactCommand>(command => command.AddedBy == "unknown"
                    && command.Details.Audience == ArtifactAudience.Public
                    && command.File.Path == TournamentArtifactFactory.ValidPath),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<AddTournamentArtifactEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should answer 201 with the new ID")]
    public async Task HandleAsync_ShouldReturnCreated_WhenAdded()
    {
        // Arrange
        var id = new TournamentArtifactId(TournamentArtifactIds.ValidArtifactId);
        var endpoint = CreateEndpoint(id);

        // Act
        await endpoint.HandleAsync(AddTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status201Created);
        endpoint.Response.Id.ShouldBe(TournamentArtifactIds.ValidArtifactId);
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData(true, StatusCodes.Status404NotFound, TestDisplayName = "Missing tournament")]
    [InlineData(false, StatusCodes.Status422UnprocessableEntity, TestDisplayName = "File not uploaded")]
    public async Task HandleAsync_ShouldMapErrors(bool notFound, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(notFound
            ? TournamentArtifactErrors.TournamentNotFound(new TournamentId(TournamentArtifactIds.ValidTournamentId))
            : TournamentArtifactErrors.FileNotUploaded);

        // Act
        await endpoint.HandleAsync(AddTournamentArtifactRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
