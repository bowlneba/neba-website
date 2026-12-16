using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxFiling;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxFiling;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxFilingEndpointTests
{
    private const string Id = "01000000000000000000000004";

    private static Mock<IQueryHandler<GetTaxFilingQuery, ErrorOr<TaxFilingDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetTaxFilingEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-filings/{id}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
    }

    [Fact(DisplayName = "HandleAsync should return the filing and its results")]
    public async Task HandleAsync_ShouldReturnFiling()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = new TaxFilingResultDto(
            new TaxReturnId("01000000000000000000000003"), new BowlerId("01000000000000000000000001"),
            "Smith, Pat", "error", "F00-000001", "TIN");
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetTaxFilingQuery(new TaxFilingId(Id)), ct))
            .ReturnsAsync((ErrorOr<TaxFilingDto>)new TaxFilingDto(
                new TaxFilingId(Id), "prepare", "completed", null, 1, [row]));
        var endpoint = Factory.Create<GetTaxFilingEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetTaxFilingRequest { Id = Id }, ct);

        // Assert
        endpoint.Response.FilingId.ShouldBe(Id);
        endpoint.Response.Returns.ShouldHaveSingleItem().ErrorField.ShouldBe("TIN");
    }

    [Fact(DisplayName = "A filing that is not there should answer 404")]
    public async Task HandleAsync_ShouldSendNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxFilingQuery>(), ct))
            .ReturnsAsync((ErrorOr<TaxFilingDto>)TaxFilingErrors.NotFound(new TaxFilingId(Id)));
        var endpoint = Factory.Create<GetTaxFilingEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetTaxFilingRequest { Id = Id }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
