using FluentValidation.TestHelper;

using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;
using Neba.Api.Features.Tournaments.SetTournamentOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class SetTournamentOilPatternRequestValidatorTests
{
    private readonly SetTournamentOilPatternRequestValidator _validator = new();

    [Fact(DisplayName = "Validate passes a complete request")]
    public void Validate_ShouldPass_WhenRequestIsValid()
    {
        // Arrange
        var request = SetTournamentOilPatternRequestFactory.Create();

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "Validate rejects a tournament ID that is not a ULID's length")]
    [InlineData("", "SetTournamentOilPatternRequest.IdRequired", TestDisplayName = "Empty")]
    [InlineData("short", "SetTournamentOilPatternRequest.IdInvalidLength", TestDisplayName = "Too short")]
    public void Validate_ShouldFail_WhenIdIsInvalid(string id, string errorCode)
    {
        // Arrange
        var request = SetTournamentOilPatternRequestFactory.Create(id: id);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Id).WithErrorCode(errorCode);
    }

    [Theory(DisplayName = "Validate rejects an oil pattern ID that is not a ULID's length")]
    [InlineData("", "SetTournamentOilPatternRequest.OilPatternIdRequired", TestDisplayName = "Empty")]
    [InlineData("short", "SetTournamentOilPatternRequest.OilPatternIdInvalidLength", TestDisplayName = "Too short")]
    public void Validate_ShouldFail_WhenOilPatternIdIsInvalid(string oilPatternId, string errorCode)
    {
        // Arrange
        var request = SetTournamentOilPatternRequestFactory.Create(oilPatternId: oilPatternId);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Pattern.OilPatternId).WithErrorCode(errorCode);
    }

#nullable disable
    [Fact(DisplayName = "Validate rejects a request with no pattern")]
    public void Validate_ShouldFail_WhenPatternIsMissing()
    {
        // Arrange
        var request = SetTournamentOilPatternRequestFactory.Create() with { Pattern = null };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Pattern).WithErrorCode("SetTournamentOilPatternRequest.PatternRequired");
    }
#nullable enable
}
