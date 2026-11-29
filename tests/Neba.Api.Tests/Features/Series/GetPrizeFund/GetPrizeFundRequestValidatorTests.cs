using Neba.Api.Features.Series.GetPrizeFund;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.GetPrizeFund;

[UnitTest]
[Component("Series")]
public sealed class GetPrizeFundRequestValidatorTests
{
    private readonly GetPrizeFundRequestValidator _validator = new();

    [Theory(DisplayName = "Validate should accept only a 26-character Series id")]
    [InlineData(26, true, TestDisplayName = "length 26, expected true")]
    [InlineData(25, false, TestDisplayName = "length 25, expected false")]
    [InlineData(0, false, TestDisplayName = "length 0, expected false")]
    public async Task Validate_ShouldCheckSeriesId(int length, bool expected)
    {
        // Arrange
        var request = new GetPrizeFundRequest { SeriesId = new string('0', length) };

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBe(expected);
    }
}