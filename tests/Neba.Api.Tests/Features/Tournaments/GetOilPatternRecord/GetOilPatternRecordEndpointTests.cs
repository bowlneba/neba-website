using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetOilPatternRecord;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetOilPatternRecord;

[UnitTest]
[Component("Tournaments")]
public sealed class GetOilPatternRecordEndpointTests
{
    private readonly Mock<IQueryHandler<GetOilPatternRecordQuery, ErrorOr<OilPatternRecordDto>>> _handler =
        new(MockBehavior.Strict);

    [Fact(DisplayName = "HandleAsync should map the pattern and its tournaments")]
    public async Task HandleAsync_ShouldMapRecord_WhenPatternExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = OilPatternRecordDtoFactory.Bogus(1, 325).Single() with { KegelId = new Guid("fec2cae3-d052-ec11-8c62-000d3a5afd36") };
        _handler
            .Setup(h => h.HandleAsync(new GetOilPatternRecordQuery { OilPatternId = dto.Id }, ct))
            .ReturnsAsync(dto);
        var endpoint = Factory.Create<GetOilPatternRecordEndpoint>(_handler.Object);

        // Act
        await endpoint.HandleAsync(new GetOilPatternRecordRequest { OilPatternId = dto.Id.Value.ToString() }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the pattern does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenPatternIsMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = OilPatternId.New();
        _handler
            .Setup(h => h.HandleAsync(new GetOilPatternRecordQuery { OilPatternId = id }, ct))
            .ReturnsAsync(OilPatternErrors.NotFound(id));
        var endpoint = Factory.Create<GetOilPatternRecordEndpoint>(_handler.Object);

        // Act
        await endpoint.HandleAsync(new GetOilPatternRecordRequest { OilPatternId = id.Value.ToString() }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}