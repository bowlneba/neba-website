using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetTaxProfile;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxProfile;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxProfileEndpointTests
{
    private static Mock<IQueryHandler<GetTaxProfileQuery, TaxProfileDto?>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetTaxProfileEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/{bowlerId}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the record to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = TaxProfileDtoFactory.Bogus(1, 3101).Single();
        GetTaxProfileQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxProfileQuery>(), ct))
            .Callback<GetTaxProfileQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(dto);
        var endpoint = Factory.Create<GetTaxProfileEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetTaxProfileRequest { BowlerId = dto.BowlerId.Value.ToString() }, ct);

        // Assert
        captured.ShouldNotBeNull().BowlerId.ShouldBe(dto.BowlerId);
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should answer 404 for an unknown bowler")]
    public async Task HandleAsync_ShouldReturn404_WhenUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxProfileQuery>(), ct)).ReturnsAsync((TaxProfileDto?)null);
        var endpoint = Factory.Create<GetTaxProfileEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetTaxProfileRequest { BowlerId = BowlerId.New().Value.ToString() }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
