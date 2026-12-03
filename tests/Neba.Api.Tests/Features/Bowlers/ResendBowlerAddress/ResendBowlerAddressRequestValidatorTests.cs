using FluentValidation.TestHelper;

using Neba.Api.Features.Bowlers.ResendBowlerAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.ResendBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class ResendBowlerAddressRequestValidatorTests
{
    private readonly ResendBowlerAddressRequestValidator _validator = new();

    [Fact(DisplayName = "A bowler ID should pass")]
    public async Task Validate_ShouldPass()
    {
        // Arrange
        var request = ResendBowlerAddressRequestFactory.Create();

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A value that is not a ULID should fail")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("01JSTX1234567890ABCDEFGHJ", TestDisplayName = "Short")]
    [InlineData("01JSTX1234567890ABCDEFGHJKM", TestDisplayName = "Long")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!", TestDisplayName = "Right length, wrong characters")]
    public async Task Validate_ShouldFail(string bowlerId)
    {
        // Arrange
        var request = ResendBowlerAddressRequestFactory.Create();
        request.BowlerId = bowlerId;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("ResendBowlerAddressRequest.BowlerIdInvalid");
    }
}