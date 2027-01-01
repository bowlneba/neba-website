using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.DeleteSidePrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.DeleteSidePrizeFund;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteSidePrizeFundEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<DeleteSidePrizeFundCommand, Deleted>> _handler = new(MockBehavior.Strict);
    private DeleteSidePrizeFundCommand? _sent;

    private DeleteSidePrizeFundEndpoint CreateEndpoint(ErrorOr<Deleted> result)
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<DeleteSidePrizeFundCommand>(), TestContext.Current.CancellationToken))
            .Callback<DeleteSidePrizeFundCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<DeleteSidePrizeFundEndpoint>(_handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the command and answer 204NoContent")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Deleted);

        // Act
        await endpoint.HandleAsync(DeleteSidePrizeFundRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        _sent.ShouldNotBeNull().TournamentId.ShouldBe(new TournamentId(SidePrizeFundIds.ValidTournamentId));
        _sent.FundId.ShouldBe(new SidePrizeFundId(SidePrizeFundIds.ValidFundId));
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
        await endpoint.HandleAsync(DeleteSidePrizeFundRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
