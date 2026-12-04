using FastEndpoints;

using Neba.Api.Messaging;
using Neba.Api.Security.GetUserCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.GetUserCounts;

[UnitTest]
[Component("Security")]
public sealed class GetUserCountsEndpointTests
{
    [Fact(DisplayName = "HandleAsync should return the counts")]
    public async Task HandleAsync_ShouldReturnCounts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<IQueryHandler<GetUserCountsQuery, UserCountsDto>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<GetUserCountsQuery>(), ct))
            .ReturnsAsync(UserCountsDtoFactory.Create(invitationsPending: 4));
        var endpoint = Factory.Create<GetUserCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        endpoint.Response.InvitationsPending.ShouldBe(4);
    }

    [Fact(DisplayName = "Configure should register an authenticated GET route for the counts")]
    public void Configure_ShouldRegisterAuthenticatedGetRoute()
    {
        // Arrange
        var handler = new Mock<IQueryHandler<GetUserCountsQuery, UserCountsDto>>(MockBehavior.Strict);

        // Act
        var endpoint = Factory.Create<GetUserCountsEndpoint>(handler.Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain(route => route.Contains("users/counts"));
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }
}
