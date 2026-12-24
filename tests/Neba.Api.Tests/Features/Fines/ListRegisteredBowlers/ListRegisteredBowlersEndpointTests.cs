using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListRegisteredBowlers;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.ListRegisteredBowlers;

[UnitTest]
[Component("Fines")]
public sealed class ListRegisteredBowlersEndpointTests
{
    private static ListRegisteredBowlersEndpoint CreateEndpoint(ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<ListRegisteredBowlersQuery, ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<ListRegisteredBowlersQuery>(query => query.TournamentId == new TournamentId(ListRegisteredBowlersRequestFactory.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<ListRegisteredBowlersEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should return OK with the mapped list")]
    public async Task HandleAsync_ShouldReturnMappedItems()
    {
        // Arrange
        var endpoint = CreateEndpoint(RegisteredBowlerDtoFactory.Bogus(2, 3102).ToErrorOr());

        // Act
        await endpoint.HandleAsync(ListRegisteredBowlersRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var endpoint = CreateEndpoint(
            BowlerFineErrors.TournamentNotFound(new TournamentId(ListRegisteredBowlersRequestFactory.ValidTournamentId)));

        // Act
        await endpoint.HandleAsync(ListRegisteredBowlersRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}