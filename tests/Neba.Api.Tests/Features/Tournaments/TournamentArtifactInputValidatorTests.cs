using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentArtifactInputValidatorTests
{
    public static TheoryData<string?, int?, int?, string?, string> Invalid => new()
    {
        { "", null, null, null, "TournamentArtifactInput.NameRequired" },
        { new string('a', 201), null, null, null, "TournamentArtifactInput.NameInvalid" },
        { null, 9, null, null, "TournamentArtifactInput.CategoryInvalid" },
        { null, null, 0, null, "TournamentArtifactInput.AudienceInvalid" },
        { null, null, null, "abc", "TournamentArtifactInput.SquadIdInvalid" }
    };

    [Theory(DisplayName = "Validate should refuse each broken rule")]
    [MemberData(nameof(Invalid))]
    public void Validate_ShouldFail_WhenARuleIsBroken(string? name, int? category, int? audience, string? squadId, string errorCode)
    {
        // Arrange
        var input = TournamentArtifactInputFactory.Create(name, category, audience, squadId);
        var validator = new TournamentArtifactInputValidator();

        // Act
        var result = validator.Validate(input);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }

    [Fact(DisplayName = "Validate should accept a good input with a squad")]
    public void Validate_ShouldSucceed_WhenInputIsValid()
    {
        // Arrange
        var input = TournamentArtifactInputFactory.Create(squadId: TournamentArtifactIds.ValidArtifactId);

        // Act
        var result = new TournamentArtifactInputValidator().Validate(input);

        // Assert
        result.IsValid.ShouldBeTrue();
    }
}