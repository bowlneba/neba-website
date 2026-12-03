using FluentValidation.TestHelper;

using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Bowlers.GetBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class GetBowlerAddressRequestValidatorTests
{
    private readonly GetBowlerAddressRequestValidator _validator = new();

    // Ulid.TryParse accepts any 26 characters (docs/learnings/backend.md); such an ID reads as not found.
    [Theory(DisplayName = "Only a 26-character ID should pass")]
    [InlineData("01JSTX1234567890ABCDEFGHJK", true, TestDisplayName = "ULID")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData("01JSTX1234567890ABCDEFGHJ", false, TestDisplayName = "Too short")]
    [InlineData("01JSTX1234567890ABCDEFGHJKL", false, TestDisplayName = "Too long")]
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
