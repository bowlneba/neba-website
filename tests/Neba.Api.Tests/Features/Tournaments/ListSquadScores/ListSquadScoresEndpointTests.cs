using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSquadScores;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListSquadScores;

[UnitTest]
[Component("Tournaments")]
public sealed class ListSquadScoresEndpointTests
{
    private static Mock<IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>> HandlerReturning(
        ErrorOr<SquadScoresDto> result,
        CancellationToken ct,
        Action<ListSquadScoresQuery>? capture = null)
    {
        var mock = new Mock<IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<ListSquadScoresQuery>(), ct))
            .Callback<ListSquadScoresQuery, CancellationToken>((query, _) => capture?.Invoke(query))
            .ReturnsAsync(result);
        return mock;
    }

    private static ListSquadScoresRequest Request(TournamentId? id = null)
        => new() { TournamentId = (id ?? TournamentId.New()).Value.ToString() };

    [Fact(DisplayName = "HandleAsync should return OK with the mapped squads when the query succeeds")]
    public async Task HandleAsync_ShouldReturnOkWithMappedSquads_WhenQuerySucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bogus = SquadScoresDtoFactory.Bogus(1, 7316).Single();
        // A row with marks, or the snapshot would not show how they map.
        var marked = SquadScoreRowDtoFactory.Create(
            advancedInSquadId: new SquadId("01JZ8K3M4N5P6Q7R8S9T0V1W2Z"), highGames: [1], bigBlockGames: [1, 2, 3]);
        var dto = bogus with { Squads = [.. bogus.Squads.Select(squad => squad with { DidNotFinish = [marked] })] };
        var endpoint = Factory.Create<ListSquadScoresEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should pass the route tournament ID to the query")]
    public async Task HandleAsync_ShouldBuildQuery_WhenRouteHasId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        ListSquadScoresQuery? captured = null;
        var handler = HandlerReturning(SquadScoresDtoFactory.Create(), ct, query => captured = query);
        var endpoint = Factory.Create<ListSquadScoresEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(tournamentId), ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.Id.ShouldBe(tournamentId);
    }

    [Fact(DisplayName = "HandleAsync should map the earlier squad a bowler advanced from")]
    public async Task HandleAsync_ShouldMapAdvancedInSquadId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlier = SquadId.New();
        var dto = SquadScoresDtoFactory.Create([SquadStandingsDtoFactory.Create(
            finished: [SquadScoreRowDtoFactory.Create(advancedInSquadId: earlier)])]);
        var endpoint = Factory.Create<ListSquadScoresEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.Response.Squads.Single().Finished.Single().AdvancedInSquadId.ShouldBe(earlier.Value.ToString());
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the tournament does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<ListSquadScoresEndpoint>(HandlerReturning(Error.NotFound(), ct).Object);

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
        var endpoint = Factory.Create<ListSquadScoresEndpoint>(
            HandlerReturning(Error.Unexpected(description: "An unexpected error occurred."), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(500);
    }

    [Fact(DisplayName = "Configure should register an anonymous GET route ending in squad-scores")]
    public void Configure_ShouldRegisterAnonymousGetRoute_WhenCreated()
    {
        // Arrange
        var handler = new Mock<IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>>(MockBehavior.Strict);

        // Act
        var endpoint = Factory.Create<ListSquadScoresEndpoint>(handler.Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain(route => route.EndsWith("/squad-scores", StringComparison.Ordinal));
        endpoint.Definition.AnonymousVerbs.ShouldNotBeEmpty();
    }
}