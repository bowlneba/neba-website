using FluentValidation.TestHelper;

using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Bowlers.GetBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class GetBowlerAddressRequestValidatorTests
{
    private readonly GetBowlerAddressRequestValidator _validator = new();

    [Theory(DisplayName = "Only a ULID should pass")]
    [InlineData("01JSTX1234567890ABCDEFGHJK", true, TestDisplayName = "ULID")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData("01JSTX1234567890ABCDEFGHJ", false, TestDisplayName = "Too short")]
    [InlineData("01JSTX1234567890ABCDEFGHJKL", false, TestDisplayName = "Too long")]
    [InlineData("01jstx1234567890abcdefghjk", true, TestDisplayName = "Lower case")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!", false, TestDisplayName = "Punctuation")]
    [InlineData("01JSTX1234567890ABCDEFGHIL", false, TestDisplayName = "Letters a ULID never holds")]
    [InlineData("81JSTX1234567890ABCDEFGHJK", false, TestDisplayName = "Beyond the largest ULID")]
    public async Task Validate_ShouldRequireUlid(string bowlerId, bool valid)
    {
        // Arrange
        var request = new GetBowlerAddressRequest { BowlerId = bowlerId };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}