using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListLaneAssignments;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListLaneAssignments;

[UnitTest]
[Component("Tournaments")]
public sealed class ListLaneAssignmentsEndpointTests
{
    private static Mock<IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>>> HandlerReturning(
        ErrorOr<LaneAssignmentsDto> result,
        CancellationToken ct,
        Action<ListLaneAssignmentsQuery>? capture = null)
    {
        var mock = new Mock<IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<ListLaneAssignmentsQuery>(), ct))
            .Callback<ListLaneAssignmentsQuery, CancellationToken>((query, _) => capture?.Invoke(query))
            .ReturnsAsync(result);
        return mock;
    }

    private static ListLaneAssignmentsRequest Request(TournamentId? id = null)
        => new() { TournamentId = (id ?? TournamentId.New()).Value.ToString() };

    [Fact(DisplayName = "HandleAsync should return OK with the mapped squads when the query succeeds")]
    public async Task HandleAsync_ShouldReturnOkWithMappedSquads_WhenQuerySucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = LaneAssignmentsDtoFactory.Bogus(1, 3101).Single();
        var endpoint = Factory.Create<ListLaneAssignmentsEndpoint>(HandlerReturning(dto, ct).Object);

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
        ListLaneAssignmentsQuery? captured = null;
        var handler = HandlerReturning(LaneAssignmentsDtoFactory.Create(), ct, query => captured = query);
        var endpoint = Factory.Create<ListLaneAssignmentsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(tournamentId), ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.Id.ShouldBe(tournamentId);
    }

    [Fact(DisplayName = "HandleAsync should return an ended tournament with no squads")]
    public async Task HandleAsync_ShouldReturnNoSquads_WhenTournamentHasEnded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = LaneAssignmentsDtoFactory.Create(hasEnded: true, squads: []);
        var endpoint = Factory.Create<ListLaneAssignmentsEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        endpoint.Response.HasEnded.ShouldBeTrue();
        endpoint.Response.Squads.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the tournament does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<ListLaneAssignmentsEndpoint>(HandlerReturning(Error.NotFound(), ct).Object);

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
        var endpoint = Factory.Create<ListLaneAssignmentsEndpoint>(
            HandlerReturning(Error.Unexpected(description: "An unexpected error occurred."), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(500);
    }

    [Fact(DisplayName = "Configure should register an anonymous GET route ending in lane-assignments")]
    public void Configure_ShouldRegisterAnonymousGetRoute_WhenCreated()
    {
        // Arrange
        var handler = new Mock<IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>>>(MockBehavior.Strict);

        // Act
        var endpoint = Factory.Create<ListLaneAssignmentsEndpoint>(handler.Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain(route => route.EndsWith("/lane-assignments", StringComparison.Ordinal));
        endpoint.Definition.AnonymousVerbs.ShouldNotBeEmpty();
    }
}
