using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListTournamentFines;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.ListTournamentFines;

[UnitTest]
[Component("Fines")]
public sealed class ListTournamentFinesEndpointTests
{
    private static ListTournamentFinesEndpoint CreateEndpoint(ErrorOr<IReadOnlyCollection<BowlerFineDto>> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<ListTournamentFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<ListTournamentFinesQuery>(query => query.TournamentId == new TournamentId(ListTournamentFinesRequestFactory.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<ListTournamentFinesEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should return OK with the mapped list")]
    public async Task HandleAsync_ShouldReturnMappedItems()
    {
        // Arrange
        var endpoint = CreateEndpoint(BowlerFineDtoFactory.Bogus(2, 3100).ToErrorOr());

        // Act
        await endpoint.HandleAsync(ListTournamentFinesRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var endpoint = CreateEndpoint(
            BowlerFineErrors.TournamentNotFound(new TournamentId(ListTournamentFinesRequestFactory.ValidTournamentId)));

        // Act
        await endpoint.HandleAsync(ListTournamentFinesRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}