using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SavePrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.SavePrizeList;

[UnitTest]
[Component("Tournaments")]
public sealed class SavePrizeListEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<SavePrizeListCommand, Updated>> _handler = new(MockBehavior.Strict);
    private SavePrizeListCommand? _sent;

    private SavePrizeListEndpoint CreateEndpoint(ErrorOr<Updated> result)
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SavePrizeListCommand>(), TestContext.Current.CancellationToken))
            .Callback<SavePrizeListCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<SavePrizeListEndpoint>(_handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the prizes, total and marks, and answer 204")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Updated);
        var request = SavePrizeListRequestFactory.Create(prizeList: PrizeListInputFactory.Create(
            [
                SidePrizeInputFactory.Create(SidePrizeKindValues.Ball, BallPrizeReasonValues.Raffle),
                SidePrizeInputFactory.Create(SidePrizeKindValues.HighSideCut, isScholarship: true)
            ],
            highSideCutTotal: 100m,
            placeMarks: [PlaceScholarshipInputFactory.Create()]));
        var bowlerId = new BowlerId(SidePrizeInputFactory.ValidBowlerId);

        // Act
        await endpoint.HandleAsync(request, TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        var sent = _sent.ShouldNotBeNull();
        sent.TournamentId.ShouldBe(new TournamentId(SavePrizeListRequestFactory.ValidTournamentId));
        sent.HighSideCutTotal.ShouldBe(100m);
        sent.PlaceMarks.ShouldBe([new PlaceScholarshipMark(bowlerId, true)]);
        sent.SidePrizes.ShouldBe(
        [
            new SidePrizeDefinition(SidePrizeKind.Ball, BallPrizeReason.Raffle, bowlerId, null, false),
            new SidePrizeDefinition(SidePrizeKind.HighSideCut, null, bowlerId, null, true)
        ]);
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound, TestDisplayName = "Unknown tournament")]
    [InlineData("NotOpen", StatusCodes.Status409Conflict, TestDisplayName = "Not open")]
    [InlineData("Duplicate", StatusCodes.Status422UnprocessableEntity, TestDisplayName = "Broken rule")]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error switch
        {
            "NotFound" => TournamentErrors.TournamentNotFound(TournamentId.New()),
            "NotOpen" => TournamentPrizeListErrors.NotOpen,
            _ => TournamentPrizeListErrors.Duplicate
        });

        // Act
        await endpoint.HandleAsync(SavePrizeListRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
