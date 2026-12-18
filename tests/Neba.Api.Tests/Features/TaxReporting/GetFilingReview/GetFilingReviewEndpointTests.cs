using FastEndpoints;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetFilingReview;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetFilingReview;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetFilingReviewEndpointTests
{
    private static Mock<IQueryHandler<GetFilingReviewQuery, FilingReviewDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetFilingReviewEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/forms/{form}/returns");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and every row and date to the response")]
    public async Task HandleAsync_ShouldReturnReview()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetFilingReviewQuery(TaxForm.Misc1099, 2026), ct))
            .ReturnsAsync(FilingReviewDtoFactory.Create());
        var endpoint = Factory.Create<GetFilingReviewEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetFilingReviewRequest { Year = 2026, Form = "1099-misc" }, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "A 1099-NEC review should map the pay amounts and the January deadline")]
    public async Task HandleAsync_ShouldMapNecPayAndDeadline()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetFilingReviewQuery(TaxForm.Nec1099, 2026), ct))
            .ReturnsAsync(FilingReviewDtoFactory.Create(
                candidates: [FilingCandidateDtoFactory.Create(pay: 2_100m)],
                returns: [FilingReturnDtoFactory.Create(pay: 2_000m, currentPay: 2_500m)]));
        var endpoint = Factory.Create<GetFilingReviewEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetFilingReviewRequest { Year = 2026, Form = "1099-nec" }, ct);

        // Assert
        endpoint.Response.IrsDeadline.ShouldBe(new DateOnly(2027, 2, 1));
        endpoint.Response.Candidates.ShouldHaveSingleItem().Pay.ShouldBe(2_100m);
        var sent = endpoint.Response.Returns.ShouldHaveSingleItem();
        sent.Pay.ShouldBe(2_000m);
        sent.CurrentPay.ShouldBe(2_500m);
    }
}
