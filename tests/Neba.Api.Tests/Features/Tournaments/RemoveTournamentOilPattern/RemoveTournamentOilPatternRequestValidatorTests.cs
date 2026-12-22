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
    [InlineData("01000000000000000000000001", true, TestDisplayName = "A ULID")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData("short", false, TestDisplayName = "Too short")]
    public void Validate_ShouldCheckIdLength(string id, bool expected)
    {
        // Arrange
        var request = new RemoveTournamentOilPatternRequest { Id = id };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.IsValid.ShouldBe(expected);
    }
}
