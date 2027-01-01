using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSidePrizeFunds;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.ListSidePrizeFunds;

[UnitTest]
[Component("Tournaments")]
public sealed class ListSidePrizeFundsEndpointTests
{
    private static ListSidePrizeFundsEndpoint CreateEndpoint(ErrorOr<SidePrizeFundsDto> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<ListSidePrizeFundsQuery, ErrorOr<SidePrizeFundsDto>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<ListSidePrizeFundsQuery>(query =>
                    query.TournamentId == new TournamentId(SidePrizeFundIds.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<ListSidePrizeFundsEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should return the funds")]
    public async Task HandleAsync_ShouldReturnFunds()
    {
        // Arrange
        var endpoint = CreateEndpoint(SidePrizeFundsDtoFactory.Create());

        // Act
        await endpoint.HandleAsync(ListSidePrizeFundsRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should answer 404 for an unknown tournament")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentErrors.TournamentNotFound(
            new TournamentId(SidePrizeFundIds.ValidTournamentId)));

        // Act
        await endpoint.HandleAsync(ListSidePrizeFundsRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
