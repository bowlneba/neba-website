using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListTournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.ListTournamentArtifacts;

[UnitTest]
[Component("Tournaments")]
public sealed class ListTournamentArtifactsEndpointTests
{
    private static ListTournamentArtifactsEndpoint CreateEndpoint(
        ErrorOr<IReadOnlyCollection<TournamentArtifactDto>> result, params Permissions[] held)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<ListTournamentArtifactsQuery, ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<ListTournamentArtifactsQuery>(query => query.TournamentId == new TournamentId(TournamentArtifactIds.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<ListTournamentArtifactsEndpoint>(
            context => context.User = new ClaimsPrincipal(new ClaimsIdentity(
                held.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test")),
            handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should leave out staff-only files and who added them without View")]
    public async Task HandleAsync_ShouldHideStaffFiles_WhenCallerLacksViewPermission()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentArtifactDtoFactory.Bogus(3, 3131).ToErrorOr());

        // Act
        await endpoint.HandleAsync(ListTournamentArtifactsRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return every file and who added it with View")]
    public async Task HandleAsync_ShouldReturnEverything_WhenCallerHasViewPermission()
    {
        // Arrange
        var endpoint = CreateEndpoint(
            TournamentArtifactDtoFactory.Bogus(3, 3132).ToErrorOr(), Permissions.ViewTournamentArtifacts);

        // Act
        await endpoint.HandleAsync(ListTournamentArtifactsRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var endpoint = CreateEndpoint(
            TournamentArtifactErrors.TournamentNotFound(new TournamentId(TournamentArtifactIds.ValidTournamentId)));

        // Act
        await endpoint.HandleAsync(ListTournamentArtifactsRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
