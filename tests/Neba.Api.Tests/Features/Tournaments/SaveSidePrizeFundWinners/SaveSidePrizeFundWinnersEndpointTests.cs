using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.SaveSidePrizeFundWinners;

[UnitTest]
[Component("Tournaments")]
public sealed class SaveSidePrizeFundWinnersEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<SaveSidePrizeFundWinnersCommand, Updated>> _handler = new(MockBehavior.Strict);
    private SaveSidePrizeFundWinnersCommand? _sent;

    private SaveSidePrizeFundWinnersEndpoint CreateEndpoint(ErrorOr<Updated> result)
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SaveSidePrizeFundWinnersCommand>(), TestContext.Current.CancellationToken))
            .Callback<SaveSidePrizeFundWinnersCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<SaveSidePrizeFundWinnersEndpoint>(_handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the command and answer 204NoContent")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Updated);

        // Act
        await endpoint.HandleAsync(SaveSidePrizeFundWinnersRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        _sent.ShouldNotBeNull().TournamentId.ShouldBe(new TournamentId(SidePrizeFundIds.ValidTournamentId));
        _sent.FundId.ShouldBe(new SidePrizeFundId(SidePrizeFundIds.ValidFundId));
        var winner = _sent.Winners.ShouldHaveSingleItem();
        winner.BowlerId.ShouldBe(new BowlerId(SidePrizeFundIds.ValidBowlerId));
        winner.Place.ShouldBe(1);
        winner.Amount.ShouldBe(600m);
        winner.IsScholarship.ShouldBeFalse();
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound, TestDisplayName = "Not found")]
    [InlineData("Conflict", StatusCodes.Status409Conflict, TestDisplayName = "Conflict")]
    [InlineData("Validation", StatusCodes.Status422UnprocessableEntity, TestDisplayName = "Broken rule")]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error switch
        {
            "NotFound" => TournamentErrors.TournamentNotFound(TournamentId.New()),
            "Conflict" => SidePrizeFundErrors.Busy,
            _ => SidePrizeFundErrors.PlacesMustEqualMoney
        });

        // Act
        await endpoint.HandleAsync(SaveSidePrizeFundWinnersRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
