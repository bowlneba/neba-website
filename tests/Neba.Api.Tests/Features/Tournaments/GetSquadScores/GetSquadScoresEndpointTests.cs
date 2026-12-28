using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetSquadScores;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetSquadScores;

[UnitTest]
[Component("Tournaments")]
public sealed class GetSquadScoresEndpointTests
{
    private static Mock<IQueryHandler<GetSquadScoresQuery, ErrorOr<GetSquadScoresDto>>> HandlerReturning(
        ErrorOr<GetSquadScoresDto> result,
        CancellationToken ct,
        Action<GetSquadScoresQuery>? capture = null)
    {
        var mock = new Mock<IQueryHandler<GetSquadScoresQuery, ErrorOr<GetSquadScoresDto>>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<GetSquadScoresQuery>(), ct))
            .Callback<GetSquadScoresQuery, CancellationToken>((query, _) => capture?.Invoke(query))
            .ReturnsAsync(result);
        return mock;
    }

    private static GetSquadScoresRequest Request(TournamentId? id = null, SquadId? squadId = null)
        => new()
        {
            TournamentId = (id ?? TournamentId.New()).Value.ToString(),
            SquadId = (squadId ?? SquadId.New()).Value.ToString()
        };

    [Fact(DisplayName = "HandleAsync should return OK with the mapped standings when the query succeeds")]
    public async Task HandleAsync_ShouldReturnOkWithMappedStandings_WhenQuerySucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bogus = GetSquadScoresDtoFactory.Bogus(1, 3687).Single();
        // A row with marks, or the snapshot would not show how they map.
        var marked = SquadScoreRowDtoFactory.Create(
            advancedInSquadId: new SquadId("01JZ8K3M4N5P6Q7R8S9T0V1W2Z"), highGames: [1], bigBlockGames: [1, 2, 3]);
        var dto = bogus with { Standings = bogus.Standings! with { DidNotFinish = [marked] } };
        var endpoint = Factory.Create<GetSquadScoresEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should give no standings when the tournament shows none")]
    public async Task HandleAsync_ShouldGiveNoStandings_WhenTournamentShowsNone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = GetSquadScoresDtoFactory.Create(hasStandings: false);
        var endpoint = Factory.Create<GetSquadScoresEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.Response.Standings.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should pass the route IDs to the query")]
    public async Task HandleAsync_ShouldBuildQuery_WhenRouteHasIds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        var squadId = SquadId.New();
        GetSquadScoresQuery? captured = null;
        var handler = HandlerReturning(GetSquadScoresDtoFactory.Create(), ct, query => captured = query);
        var endpoint = Factory.Create<GetSquadScoresEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(tournamentId, squadId), ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(tournamentId);
        captured.SquadId.ShouldBe(squadId);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the squad does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<GetSquadScoresEndpoint>(HandlerReturning(Error.NotFound(), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 500 when the query returns a non-NotFound error")]
    public async Task HandleAsync_ShouldReturn500_WhenQueryReturnsOtherError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<GetSquadScoresEndpoint>(
            HandlerReturning(Error.Unexpected(description: "An unexpected error occurred."), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(500);
    }
}