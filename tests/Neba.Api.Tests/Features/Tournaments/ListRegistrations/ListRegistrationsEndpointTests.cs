using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListRegistrations;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListRegistrations;

[UnitTest]
[Component("Tournaments")]
public sealed class ListRegistrationsEndpointTests
{
    private static Mock<IQueryHandler<ListRegistrationsQuery, ErrorOr<SquadRegistrationsDto>>> HandlerReturning(
        ErrorOr<SquadRegistrationsDto> result,
        CancellationToken ct,
        Action<ListRegistrationsQuery>? capture = null)
    {
        var mock = new Mock<IQueryHandler<ListRegistrationsQuery, ErrorOr<SquadRegistrationsDto>>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<ListRegistrationsQuery>(), ct))
            .Callback<ListRegistrationsQuery, CancellationToken>((query, _) => capture?.Invoke(query))
            .ReturnsAsync(result);
        return mock;
    }

    private static ListRegistrationsRequest Request(TournamentId? tournamentId = null, SquadId? squadId = null)
        => new()
        {
            TournamentId = (tournamentId ?? TournamentId.New()).Value.ToString(),
            SquadId = (squadId ?? SquadId.New()).Value.ToString()
        };

    [Fact(DisplayName = "HandleAsync should return OK with the mapped registrations when the query succeeds")]
    public async Task HandleAsync_ShouldReturnOkWithMappedRegistrations_WhenQuerySucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = SquadRegistrationsDtoFactory.Bogus(1, 3671).Single();
        var endpoint = Factory.Create<ListRegistrationsEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Theory(DisplayName = "HandleAsync should keep each mark in its own field")]
    [InlineData(true, false, false, TestDisplayName = "Membership")]
    [InlineData(false, true, false, TestDisplayName = "Re-entry")]
    [InlineData(false, false, true, TestDisplayName = "Hall of Fame")]
    public async Task HandleAsync_ShouldKeepTheMarksApart_WhenARowHasOne(bool membership, bool reentry, bool hallOfFame)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = SquadRegistrationsDtoFactory.Create(registrations:
        [
            RegistrationDtoFactory.Create(
                status: "Reserved", boughtMembership: membership, isReentry: reentry, hallOfFame: hallOfFame, hasLane: false)
        ]);
        var endpoint = Factory.Create<ListRegistrationsEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        var row = endpoint.Response.Registrations.Single();
        row.Status.ShouldBe("Reserved");
        row.LaneNumber.ShouldBeNull();
        row.SpotLetter.ShouldBeNull();
        row.BoughtMembership.ShouldBe(membership);
        row.IsReentry.ShouldBe(reentry);
        row.HallOfFame.ShouldBe(hallOfFame);
    }

    [Fact(DisplayName = "HandleAsync should say when not every pair is known, and give no most")]
    public async Task HandleAsync_ShouldKeepTheUnknowns_WhenTheCenterIsNotKnown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = SquadRegistrationsDtoFactory.Create(
            lanePairs: [LanePairDtoFactory.Create(hasMax: false)], allPairsKnown: false);
        var endpoint = Factory.Create<ListRegistrationsEndpoint>(HandlerReturning(dto, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.Response.AllPairsKnown.ShouldBeFalse();
        endpoint.Response.LanePairs.Single().MaxBowlers.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should pass both route IDs to the query")]
    public async Task HandleAsync_ShouldBuildQuery_WhenRouteHasIds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        var squadId = SquadId.New();
        ListRegistrationsQuery? captured = null;
        var handler = HandlerReturning(SquadRegistrationsDtoFactory.Create(), ct, query => captured = query);
        var endpoint = Factory.Create<ListRegistrationsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(tournamentId, squadId), ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(tournamentId);
        captured.SquadId.ShouldBe(squadId);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the squad is not found")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<ListRegistrationsEndpoint>(HandlerReturning(Error.NotFound(), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 500 when the query returns any other error")]
    public async Task HandleAsync_ShouldReturn500_WhenQueryReturnsOtherError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<ListRegistrationsEndpoint>(HandlerReturning(Error.Unexpected(), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(500);
    }
}