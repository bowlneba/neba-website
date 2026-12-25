using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournamentSideCuts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetTournamentSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class GetTournamentSideCutsEndpointTests
{
    private const string ValidId = "01000000000000000000000001";

    private static GetTournamentSideCutsEndpoint CreateEndpoint(ErrorOr<TournamentSideCutsDto> result)
    {
        var handler = new Mock<IQueryHandler<GetTournamentSideCutsQuery, ErrorOr<TournamentSideCutsDto>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<GetTournamentSideCutsQuery>(q => q.TournamentId == new TournamentId(ValidId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return Factory.Create<GetTournamentSideCutsEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync returns the tournament's side cuts")]
    public async Task HandleAsync_ShouldReturnSideCuts()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentSideCutsDtoFactory.Create());

        // Act
        await endpoint.HandleAsync(new GetTournamentSideCutsRequest { Id = ValidId }, TestContext.Current.CancellationToken);

        // Assert
        endpoint.Response.Items.Single().ShouldBeEquivalentTo(TournamentSideCutResponseFactory.Create(
            sideCutId: TournamentSideCutDtoFactory.Create().SideCutId.ToString()));
    }

    [Fact(DisplayName = "HandleAsync returns every side cut as the API sends it")]
    public async Task HandleAsync_ShouldReturnEverySideCut()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentSideCutsDtoFactory.Bogus(1, 3772).Single());

        // Act
        await endpoint.HandleAsync(new GetTournamentSideCutsRequest { Id = ValidId }, TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync returns 404 when the tournament is not found")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var endpoint = CreateEndpoint(TournamentErrors.TournamentNotFound(new TournamentId(ValidId)));

        // Act
        await endpoint.HandleAsync(new GetTournamentSideCutsRequest { Id = ValidId }, TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}