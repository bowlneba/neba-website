using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.MakePrizeList;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.MakePrizeList;

[UnitTest]
[Component("Tournaments")]
public sealed class MakePrizeListEndpointTests
{
    private static MakePrizeListEndpoint CreateEndpoint(ErrorOr<SavedPrizeListCopies> result)
    {
        var handler = new Mock<NebaMessaging.ICommandHandler<MakePrizeListCommand, SavedPrizeListCopies>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<MakePrizeListCommand>(command =>
                    command.TournamentId == new TournamentId(SavePrizeListRequestFactory.ValidTournamentId)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<MakePrizeListEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should answer with both copies, up to date")]
    public async Task HandleAsync_ShouldReturnCopies()
    {
        // Arrange
        var copies = SavedPrizeListCopiesFactory.Create();
        var endpoint = CreateEndpoint(copies);

        // Act
        await endpoint.HandleAsync(MakePrizeListRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.Response.Public.ArtifactId.ShouldBe(copies.Public.ArtifactId.ToString());
        endpoint.Response.Usbc.ArtifactId.ShouldBe(copies.Usbc.ArtifactId.ToString());
        endpoint.Response.Public.MadeAtUtc.ShouldBe(SavedPrizeListCopiesFactory.ValidMadeAtUtc);
        endpoint.Response.Public.IsOutOfDate.ShouldBeFalse();
        endpoint.Response.Usbc.IsOutOfDate.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should answer 409 when nothing is saved")]
    public async Task HandleAsync_ShouldReturnConflict()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentPrizeListErrors.NotSaved);

        // Act
        await endpoint.HandleAsync(MakePrizeListRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}
