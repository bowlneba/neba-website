using FluentValidation.TestHelper;

using Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.RemoveTournamentOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class RemoveTournamentOilPatternRequestValidatorTests
{
    private readonly RemoveTournamentOilPatternRequestValidator _validator = new();

    [Theory(DisplayName = "Validate accepts only a 26-character tournament ID")]
    [InlineData("01000000000000000000000001", null, TestDisplayName = "A ULID")]
    [InlineData("", "RemoveTournamentOilPatternRequest.IdRequired", TestDisplayName = "Empty")]
    [InlineData("short", "RemoveTournamentOilPatternRequest.IdInvalidLength", TestDisplayName = "Too short")]
    public void Validate_ShouldCheckIdLength_WhenValidating(string id, string? errorCode)
    {
        // Arrange
        var request = new RemoveTournamentOilPatternRequest { Id = id };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.IsValid.ShouldBe(errorCode is null);
        if (errorCode is not null)
        {
            result.ShouldHaveValidationErrorFor(r => r.Id).WithErrorCode(errorCode);
        }
    }
}
