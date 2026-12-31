using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SetLineageAmounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.SetLineageAmounts;

[UnitTest]
[Component("Tournaments")]
public sealed class SetLineageAmountsEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<SetLineageAmountsCommand, Updated>> _handler =
        new(MockBehavior.Strict);

    private SetLineageAmountsCommand? _sent;

    private SetLineageAmountsEndpoint CreateEndpoint(ErrorOr<Updated> result)
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SetLineageAmountsCommand>(), TestContext.Current.CancellationToken))
            .Callback<SetLineageAmountsCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<SetLineageAmountsEndpoint>(_handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the amounts and answer 204")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Updated);
        var request = SetLineageAmountsRequestFactory.Create(trophyDonation: null, typedFinalsGames: 14);

        // Act
        await endpoint.HandleAsync(request, TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        _sent.ShouldBe(new SetLineageAmountsCommand
        {
            TournamentId = new TournamentId(SetLineageAmountsRequestFactory.ValidTournamentId),
            LineageRate = 3.50m,
            TrophyDonation = null,
            TypedFinalsGames = 14
        });
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound)]
    [InlineData("Busy", StatusCodes.Status409Conflict)]
    [InlineData("Rate", StatusCodes.Status422UnprocessableEntity)]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error switch
        {
            "NotFound" => TournamentErrors.TournamentNotFound(TournamentId.New()),
            "Busy" => TournamentLineageErrors.Busy,
            _ => TournamentLineageErrors.RateOutOfRange
        });

        // Act
        await endpoint.HandleAsync(SetLineageAmountsRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
