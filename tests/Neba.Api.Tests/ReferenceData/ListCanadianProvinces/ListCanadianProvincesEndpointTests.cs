using FastEndpoints;

using Neba.Api.Messaging;
using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.ReferenceData;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesEndpointTests
{
    [Fact(DisplayName = "HandleAsync should return OK with mapped provinces when query succeeds")]
    public async Task HandleAsync_ShouldReturnOkWithMappedProvinces_WhenQuerySucceeds()
    {
        // Arrange
        IReadOnlyCollection<CanadianProvinceDto> dtos =
        [
            CanadianProvinceDtoFactory.Create(name: "Ontario", code: "ON"),
            CanadianProvinceDtoFactory.Create(name: "Quebec", code: "QC")
        ];

        var cancellationToken = TestContext.Current.CancellationToken;

        var queryHandlerMock = new Mock<IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>>(MockBehavior.Strict);
        queryHandlerMock
            .Setup(handler => handler.HandleAsync(
                It.IsAny<ListCanadianProvincesQuery>(),
                cancellationToken))
            .ReturnsAsync(dtos);

        var endpoint = Factory.Create<ListCanadianProvincesEndpoint>(queryHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(cancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "Configure should register anonymous GET route at /reference-data/canadian-provinces")]
    public void Configure_ShouldRegisterAnonymousGetRoute_AtExpectedPath()
    {
        // Arrange
        var queryHandlerMock = new Mock<IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>>(MockBehavior.Strict);

        // Act
        var endpoint = Factory.Create<ListCanadianProvincesEndpoint>(queryHandlerMock.Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain(route => route.Contains("canadian-provinces"), "should be under the /reference-data group");
        endpoint.Definition.AnonymousVerbs.ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return OK with empty collection when no provinces are returned")]
    public async Task HandleAsync_ShouldReturnOkWithEmptyCollection_WhenNoProvincesReturned()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var queryHandlerMock = new Mock<IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>>(MockBehavior.Strict);
        queryHandlerMock
            .Setup(handler => handler.HandleAsync(
                It.IsAny<ListCanadianProvincesQuery>(),
                cancellationToken))
            .ReturnsAsync([]);

        var endpoint = Factory.Create<ListCanadianProvincesEndpoint>(queryHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(cancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        endpoint.Response.ShouldNotBeNull();
        endpoint.Response.TotalItems.ShouldBe(0);
        endpoint.Response.Items.ShouldBeEmpty();
    }
}
