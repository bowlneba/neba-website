using FluentValidation.TestHelper;

using Neba.Api.Features.Tournaments.GetTournamentSideCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.GetTournamentSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class GetTournamentSideCutsRequestValidatorTests
{
    [Theory(DisplayName = "Id must be a ULID")]
    [InlineData("01000000000000000000000001", true, TestDisplayName = "A ULID")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData("0100", false, TestDisplayName = "Too short")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!", false, TestDisplayName = "26 characters that are not a ULID")]
    public void Validate_ShouldCheckId(string id, bool valid)
    {
        // Arrange
        var validator = new GetTournamentSideCutsRequestValidator();

        // Act
        var result = validator.TestValidate(new GetTournamentSideCutsRequest { Id = id });

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
