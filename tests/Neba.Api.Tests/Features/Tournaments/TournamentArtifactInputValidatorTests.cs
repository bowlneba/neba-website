using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentArtifactInputValidatorTests
{
    public static TheoryData<TournamentArtifactInput, string> Invalid => new()
    {
        { TournamentArtifactInputFactory.Create(name: ""), "TournamentArtifactInput.NameRequired" },
        { TournamentArtifactInputFactory.Create(name: new string('a', 201)), "TournamentArtifactInput.NameInvalid" },
        { TournamentArtifactInputFactory.Create(category: 9), "TournamentArtifactInput.CategoryInvalid" },
        { TournamentArtifactInputFactory.Create(audience: 0), "TournamentArtifactInput.AudienceInvalid" },
        { TournamentArtifactInputFactory.Create(squadId: "abc"), "TournamentArtifactInput.SquadIdInvalid" }
    };

    [Theory(DisplayName = "Validate should refuse each broken rule")]
    [MemberData(nameof(Invalid))]
    public void Validate_ShouldFail_WhenARuleIsBroken(TournamentArtifactInput input, string errorCode)
    {
        // Arrange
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
