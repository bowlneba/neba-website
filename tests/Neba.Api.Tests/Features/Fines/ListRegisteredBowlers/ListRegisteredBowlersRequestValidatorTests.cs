using Neba.Api.Features.Fines.ListRegisteredBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.ListRegisteredBowlers;

[UnitTest]
[Component("Fines")]
public sealed class ListRegisteredBowlersRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a tournament ID")]
    public void Validate_ShouldSucceed_WhenTournamentIdIsValid()
    {
        // Arrange
        var request = ListRegisteredBowlersRequestFactory.Create();

        // Act
        var result = new ListRegisteredBowlersRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a tournament ID that is not a ULID")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("abc", TestDisplayName = "too short")]
    public void Validate_ShouldFail_WhenTournamentIdIsInvalid(string tournamentId)
    {
        // Arrange
        var request = ListRegisteredBowlersRequestFactory.Create(tournamentId);

        // Act
        var result = new ListRegisteredBowlersRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }
}
