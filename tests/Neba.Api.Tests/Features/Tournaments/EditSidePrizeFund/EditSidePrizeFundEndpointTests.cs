using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditSidePrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.EditSidePrizeFund;

[UnitTest]
[Component("Tournaments")]
public sealed class EditSidePrizeFundEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<EditSidePrizeFundCommand, Updated>> _handler = new(MockBehavior.Strict);
    private EditSidePrizeFundCommand? _sent;

    private EditSidePrizeFundEndpoint CreateEndpoint(ErrorOr<Updated> result)
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<EditSidePrizeFundCommand>(), TestContext.Current.CancellationToken))
            .Callback<EditSidePrizeFundCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<EditSidePrizeFundEndpoint>(_handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the command and answer 204NoContent")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Updated);

        // Act
        await endpoint.HandleAsync(EditSidePrizeFundRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        _sent.ShouldNotBeNull().TournamentId.ShouldBe(new TournamentId(SidePrizeFundIds.ValidTournamentId));
        _sent.FundId.ShouldBe(new SidePrizeFundId(SidePrizeFundIds.ValidFundId));
        var fund = _sent.Fund;
        fund.Name.ShouldBe("Youth Prize Fund");
        fund.MaximumAge.ShouldBe(17);
        fund.Gender.ShouldBeNull();
        fund.NebaMoney.ShouldBe(100m);
        fund.Contributions.ShouldHaveSingleItem().Amount.ShouldBe(500m);
        fund.Places.ShouldHaveSingleItem().Amount.ShouldBe(600m);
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
        await endpoint.HandleAsync(EditSidePrizeFundRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
