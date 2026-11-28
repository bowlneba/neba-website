using Neba.Api.Features.Series.MakeFinaleOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.MakeFinaleOfficial;

[UnitTest]
[Component("Series")]
public sealed class MakeFinaleOfficialRequestValidatorTests
{
    [Theory(DisplayName = "Validate should check the Version and each override amount, and refuse a position listed twice")]
    [InlineData(1, 1, 175, 2, null, TestDisplayName = "valid")]
    [InlineData(-1, 1, 175, 2, "MakeFinaleOfficialRequest.VersionInvalid", TestDisplayName = "negative Version")]
    [InlineData(1, 0, 175, 2, "MakeFinaleOfficialRequest.PositionInvalid", TestDisplayName = "position zero")]
    [InlineData(1, 1, -1, 2, "MakeFinaleOfficialRequest.AmountInvalid", TestDisplayName = "negative amount")]
    [InlineData(1, 1, 175, 1, "MakeFinaleOfficialRequest.DuplicatePosition", TestDisplayName = "position twice")]
    public async Task Validate_ShouldCheckRequest(int version, int position, int amount, int secondPosition, string? code)
    {
        // Arrange
        var request = MakeFinaleOfficialRequestFactory.Create(official: MakeFinaleOfficialInputFactory.Create(version,
        [
            SeriesPayoutAmountInputFactory.Create(position, amount),
            SeriesPayoutAmountInputFactory.Create(secondPosition),
        ]));

        // Act
        var result = await new MakeFinaleOfficialRequestValidator().ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldBe(code is null ? [] : [code]);
    }
}
