using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxYearReadiness;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxYearReadinessEndpointTests
{
    private static Mock<IQueryHandler<GetTaxYearReadinessQuery, TaxYearReadinessDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetTaxYearReadinessEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/readiness");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the checks to the response")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        GetTaxYearReadinessQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearReadinessQuery>(), ct))
            .Callback<GetTaxYearReadinessQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(TaxYearReadinessDtoFactory.Bogus(1, 2976).Single());
        var endpoint = Factory.Create<GetTaxYearReadinessEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetTaxYearReadinessRequestFactory.Create(year: 2026), ct);

        // Assert
        captured.ShouldBe(GetTaxYearReadinessQueryFactory.Create(year: 2026));
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should map IsWarning to the warning severity and the rest to blocking")]
    public async Task HandleAsync_ShouldMapIsWarningToSeverity()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearReadinessQuery>(), ct))
            .ReturnsAsync(TaxYearReadinessDtoFactory.Create(checks:
            [
                ReadinessCheckDtoFactory.Create(ReadinessCheckKind.SeriesPlacementStale),
                ReadinessCheckDtoFactory.Create(ReadinessCheckKind.ResultsNotRecorded)
            ]));
        var endpoint = Factory.Create<GetTaxYearReadinessEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetTaxYearReadinessRequestFactory.Create(), ct);

        // Assert
        endpoint.Response.Checks.Select(check => check.Severity)
            .ShouldBe([ReadinessSeverityValues.Warning, ReadinessSeverityValues.Blocking]);
        endpoint.Response.IsReady.ShouldBeFalse();
    }
}
