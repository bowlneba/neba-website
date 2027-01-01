using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetBowlerYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetBowlerYearlyEarningsEndpointTests
{
    private static Mock<IQueryHandler<GetBowlerYearlyEarningsQuery, ErrorOr<BowlerYearlyEarningsDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetBowlerYearlyEarningsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/earnings/{bowlerId}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the sources to the response")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        GetBowlerYearlyEarningsQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetBowlerYearlyEarningsQuery>(), ct))
            .Callback<GetBowlerYearlyEarningsQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(BowlerYearlyEarningsDtoFactory.Bogus(1, 2975).Single());
        var endpoint = Factory.Create<GetBowlerYearlyEarningsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetBowlerYearlyEarningsRequestFactory.Create(year: 2026, bowlerId: bowlerId), ct);

        // Assert
        captured.ShouldBe(GetBowlerYearlyEarningsQueryFactory.Create(year: 2026, bowlerId: bowlerId));
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should map each side prize fund win")]
    public async Task HandleAsync_ShouldMapSideFundEarnings()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var win = SideFundEarningDtoFactory.Create(isScholarship: true);
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetBowlerYearlyEarningsQuery>(), ct))
            .ReturnsAsync(BowlerYearlyEarningsDtoFactory.Create(sideFundEarnings: [win]));
        var endpoint = Factory.Create<GetBowlerYearlyEarningsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetBowlerYearlyEarningsRequestFactory.Create(), ct);

        // Assert
        var row = endpoint.Response.SideFundEarnings.ShouldHaveSingleItem();
        row.TournamentId.ShouldBe(win.TournamentId.ToString());
        row.TournamentName.ShouldBe(win.TournamentName);
        row.EndDate.ShouldBe(win.EndDate);
        row.FundName.ShouldBe(win.FundName);
        row.Amount.ShouldBe(win.Amount);
        row.IsScholarship.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync should answer 404 when the bowler is not found")]
    public async Task HandleAsync_ShouldAnswer404_WhenBowlerNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetBowlerYearlyEarningsQuery>(), ct))
            .ReturnsAsync(TaxReportingErrors.BowlerNotFound(bowlerId));
        var endpoint = Factory.Create<GetBowlerYearlyEarningsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetBowlerYearlyEarningsRequestFactory.Create(bowlerId: bowlerId), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}