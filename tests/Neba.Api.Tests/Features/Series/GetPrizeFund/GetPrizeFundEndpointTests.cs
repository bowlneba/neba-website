using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetPrizeFund;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.GetPrizeFund;

[UnitTest]
[Component("Series")]
public sealed class GetPrizeFundEndpointTests
{
    private const string ValidSeriesId = "01000000000000000000000001";

    private static Mock<IQueryHandler<GetPrizeFundQuery, ErrorOr<PrizeFundDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route at /series/{id}/prize-fund that needs the Series.ManagePayouts permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetPrizeFundEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/prize-fund");
        endpoint.Definition.PreBuiltUserPolicies!.ShouldBe(["Permission:Series.ManagePayouts"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should return OK with every field mapped, including a row with no amount and a row with a payout")]
    public async Task HandleAsync_ShouldMapEveryField()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var payout = SavedPayoutDtoFactory.Create(amount: 175m);
        var fund = PrizeFundDtoFactory.Create(
            version: 7,
            expectedPositionCount: 12,
            finalistCount: 4,
            positions:
            [
                PrizeFundRowDtoFactory.Create(5, 200m, payout),
                PrizeFundRowDtoFactory.Create(6, omitAmount: true),
            ]);
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.Is<GetPrizeFundQuery>(q => q.SeriesId == new SeriesId(ValidSeriesId)), ct))
            .ReturnsAsync(fund);
        var endpoint = Factory.Create<GetPrizeFundEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetPrizeFundRequest { SeriesId = ValidSeriesId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        var response = endpoint.Response;
        response.Version.ShouldBe(7);
        response.ExpectedPositionCount.ShouldBe(12);
        response.FinalistCount.ShouldBe(4);
        var rows = response.Positions.ToList();
        rows.Select(row => (row.Position, row.Amount)).ShouldBe([(5, 200m), (6, null)]);
        rows[0].Payout!.BowlerId.ShouldBe(payout.BowlerId.Value.ToString());
        rows[0].Payout!.BowlerName.ShouldBe(payout.BowlerName);
        rows[0].Payout!.Amount.ShouldBe(175m);
        rows[1].Payout.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the Series does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetPrizeFundQuery>(), ct))
            .ReturnsAsync(SeriesErrors.NotFound(new SeriesId(ValidSeriesId)));
        var endpoint = Factory.Create<GetPrizeFundEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetPrizeFundRequest { SeriesId = ValidSeriesId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}
