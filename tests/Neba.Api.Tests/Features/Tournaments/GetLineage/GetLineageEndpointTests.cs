using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetLineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.GetLineage;

[UnitTest]
[Component("Tournaments")]
public sealed class GetLineageEndpointTests
{
    private const string Id = SetLineageAmountsRequestFactory.ValidTournamentId;

    private static GetLineageEndpoint CreateEndpoint(ErrorOr<LineageDto> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<GetLineageQuery, ErrorOr<LineageDto>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<GetLineageQuery>(query => query.TournamentId == new TournamentId(Id)),
                TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<GetLineageEndpoint>(handler.Object);
    }

    private static GetLineageRequest Request() => new() { TournamentId = Id };

    [Fact(DisplayName = "HandleAsync should return the statement")]
    public async Task HandleAsync_ShouldReturnStatement()
    {
        // Arrange
        var official = LineageFiguresFactory.Create(
            gamesNotFinished: 2, artifactId: new TournamentArtifactId(LineageResponseFactory.ValidArtifactId));
        var endpoint = CreateEndpoint(LineageDtoFactory.Create(
            typedFinalsGames: 48, games: LineageGamesFactory.Create(squads: [LineageGamesFactory.Squad(teams: 20)]),
            official: official, officialDiffers: true));

        // Act
        await endpoint.HandleAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should leave out money without a rate")]
    public async Task HandleAsync_ShouldLeaveOutMoney_WhenNoRate()
    {
        // Arrange
        var endpoint = CreateEndpoint(LineageDtoFactory.Create(lineageRate: null));

        // Act
        await endpoint.HandleAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.Response.Lineage.ShouldBeNull();
        endpoint.Response.AmountOwed.ShouldBeNull();
        endpoint.Response.Official.ShouldBeNull();
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound)]
    [InlineData("Cancelled", StatusCodes.Status409Conflict)]
    [InlineData("Failure", StatusCodes.Status500InternalServerError)]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error switch
        {
            "NotFound" => TournamentErrors.TournamentNotFound(TournamentId.New()),
            "Cancelled" => TournamentLineageErrors.Cancelled,
            _ => Error.Failure("Lineage.Unreadable", "Broken.")
        });

        // Act
        await endpoint.HandleAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}