using FastEndpoints;

using Neba.Api.Features.TaxReporting.ListTinDifferences;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.ListTinDifferences;

[UnitTest]
[Component("TaxReporting")]
public sealed class ListTinDifferencesEndpointTests
{
    private static Mock<IQueryHandler<ListTinDifferencesQuery, IReadOnlyCollection<TinDifferenceDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListTinDifferencesEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/differences");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map each bowler to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListTinDifferencesQuery>(), ct))
            .ReturnsAsync(TinDifferenceDtoFactory.Bogus(3, 3102));
        var endpoint = Factory.Create<ListTinDifferencesEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
