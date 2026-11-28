using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Api.Features.Series.SetFinaleOrder;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.SetFinaleOrder;

[UnitTest]
[Component("Series")]
public sealed class SetFinaleOrderRequestValidatorTests
{
    private const string First = "01000000000000000000000001";

    private static async Task<IEnumerable<string>> CodesAsync(SetFinaleOrderInput input)
        => (await new SetFinaleOrderRequestValidator().ValidateAsync(
                SetFinaleOrderRequestFactory.Create(finishingOrder: input), TestContext.Current.CancellationToken))
            .Errors.Select(e => e.ErrorCode);

    [Fact(DisplayName = "Validate should pass for different 26-character bowler ids")]
    public async Task Validate_ShouldPass_ForValidOrder()
    {
        // Arrange
        var input = SetFinaleOrderInputFactory.Create(version: 0);

        // Act
        var codes = await CodesAsync(input);

        // Assert
        codes.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Validate should fail for a bowler listed twice, a short id and a negative Version")]
    [InlineData(First, First, 0, "SetFinaleOrderRequest.DuplicateBowler", TestDisplayName = "the same bowler twice")]
    [InlineData(First, "short", 0, "SetFinaleOrderRequest.BowlerIdInvalidLength", TestDisplayName = "short id")]
    [InlineData(First, "01000000000000000000000002", -1, "SetFinaleOrderRequest.VersionInvalid", TestDisplayName = "negative Version")]
    public async Task Validate_ShouldFail_ForBadOrder(string first, string second, int version, string code)
    {
        // Arrange
        var input = SetFinaleOrderInputFactory.Create(version, [first, second]);

        // Act
        var codes = await CodesAsync(input);

        // Assert
        codes.ShouldContain(code);
    }

#nullable disable
    [Fact(DisplayName = "Validate should fail with BowlerIdsRequired for a missing list")]
    public async Task Validate_ShouldFail_ForMissingList()
    {
        // Arrange
        var input = new SetFinaleOrderInput { Version = 1, BowlerIds = null };

        // Act
        var codes = await CodesAsync(input);

        // Assert
        codes.ShouldBe(["SetFinaleOrderRequest.BowlerIdsRequired"]);
    }
#nullable enable
}
