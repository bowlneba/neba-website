using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSideCuts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class ListSideCutsEndpointTests
{
    [Fact(DisplayName = "HandleAsync maps side cuts and profiles, with the gender by name")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = SideCutsDtoFactory.Create(profiles:
            [SideCutProfileFactory.Create(Neba.Api.Features.Bowlers.Domain.Gender.Female, 50, 59)]);
        var handler = new Mock<IQueryHandler<ListSideCutsQuery, SideCutsDto>>(MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<ListSideCutsQuery>(), ct)).ReturnsAsync(dto);
        var endpoint = Factory.Create<ListSideCutsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        var id = SideCutDtoFactory.Create().Id.ToString();
        endpoint.Response.SideCuts.Single().ShouldBeEquivalentTo(SideCutResponseFactory.Create(id: id));
        var profile = endpoint.Response.Profiles.Single();
        profile.Gender.ShouldBe("Female");
        profile.MinimumAge.ShouldBe(50);
        profile.MaximumAge.ShouldBe(59);
        profile.SideCutIds.ShouldBe([id]);
    }

    [Fact(DisplayName = "HandleAsync returns the whole list as the API sends it")]
    public async Task HandleAsync_ShouldReturnTheWholeList()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<IQueryHandler<ListSideCutsQuery, SideCutsDto>>(MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<ListSideCutsQuery>(), ct))
            .ReturnsAsync(SideCutsDtoFactory.Bogus(1, 3771).Single());
        var endpoint = Factory.Create<ListSideCutsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        await Verify(endpoint.Response);
    }
}