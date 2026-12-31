using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetPrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.GetPrizeList;

[UnitTest]
[Component("Tournaments")]
public sealed class GetPrizeListEndpointTests
{
    private static GetPrizeListEndpoint CreateEndpoint(ErrorOr<PrizeListDto> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<GetPrizeListQuery, ErrorOr<PrizeListDto>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<GetPrizeListQuery>(query =>
                    query.TournamentId == new TournamentId(SavePrizeListRequestFactory.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<GetPrizeListEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should return the prize list")]
    public async Task HandleAsync_ShouldReturnPrizeList()
    {
        // Arrange
        var endpoint = CreateEndpoint(PrizeListDtoFactory.Create());

        // Act
        await endpoint.HandleAsync(GetPrizeListRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should leave out a copy that was never made")]
    public async Task HandleAsync_ShouldLeaveOutMissingCopy()
    {
        // Arrange
        var endpoint = CreateEndpoint(PrizeListDtoFactory.Create());

        // Act
        await endpoint.HandleAsync(GetPrizeListRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.Response.UsbcCopy.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should answer 404 for an unknown tournament")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentErrors.TournamentNotFound(
            new TournamentId(SavePrizeListRequestFactory.ValidTournamentId)));

        // Act
        await endpoint.HandleAsync(GetPrizeListRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
