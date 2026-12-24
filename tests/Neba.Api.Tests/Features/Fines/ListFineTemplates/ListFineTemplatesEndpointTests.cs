using FastEndpoints;

using Neba.Api.Features.Fines.ListFineTemplates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.ListFineTemplates;

[UnitTest]
[Component("Fines")]
public sealed class ListFineTemplatesEndpointTests
{
    [Fact(DisplayName = "HandleAsync should return OK with the mapped list of fines")]
    public async Task HandleAsync_ShouldReturnMappedTemplates()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.IQueryHandler<ListFineTemplatesQuery, IReadOnlyCollection<FineTemplateDto>>>(
            MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<ListFineTemplatesQuery>(), ct))
            .ReturnsAsync(FineTemplateDtoFactory.Bogus(2, 8412));
        var endpoint = Factory.Create<ListFineTemplatesEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
