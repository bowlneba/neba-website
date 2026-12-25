using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListOutstandingFines;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.ListOutstandingFines;

[UnitTest]
[Component("Fines")]
public sealed class ListOutstandingFinesEndpointTests
{
    private static ListOutstandingFinesEndpoint CreateEndpoint(ErrorOr<IReadOnlyCollection<BowlerFineDto>> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<ListOutstandingFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<ListOutstandingFinesQuery>(query => query.TournamentId == new TournamentId(ListOutstandingFinesRequestFactory.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<ListOutstandingFinesEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should return OK with the mapped list")]
    public async Task HandleAsync_ShouldReturnMappedItems()
    {
        // Arrange
        var endpoint = CreateEndpoint(BowlerFineDtoFactory.Bogus(2, 3101).ToErrorOr());

        // Act
        await endpoint.HandleAsync(ListOutstandingFinesRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var endpoint = CreateEndpoint(
            BowlerFineErrors.TournamentNotFound(new TournamentId(ListOutstandingFinesRequestFactory.ValidTournamentId)));

        // Act
        await endpoint.HandleAsync(ListOutstandingFinesRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}