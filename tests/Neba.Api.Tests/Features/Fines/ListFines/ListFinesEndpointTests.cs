using FastEndpoints;

using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListFines;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.ListFines;

[UnitTest]
[Component("Fines")]
public sealed class ListFinesEndpointTests
{
    [Fact(DisplayName = "HandleAsync should pass the filter and page on and return one page")]
    public async Task HandleAsync_ShouldReturnPage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new Mock<NebaMessaging.IQueryHandler<ListFinesQuery, PagedResult<BowlerFineDto>>>(MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(
                It.Is<ListFinesQuery>(query => query.Year == 2027 && query.Status == FineStatus.Paid
                    && query.Page == 2 && query.PageSize == 2),
                ct))
            .ReturnsAsync(new PagedResult<BowlerFineDto>(BowlerFineDtoFactory.Bogus(2, 3201), 5));
        var endpoint = Factory.Create<ListFinesEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ListFinesRequestFactory.Create(status: "Paid", page: 2, pageSize: 2), ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
