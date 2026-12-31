using Neba.Api.Features.Tournaments.GetLineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetLineage;

[UnitTest]
[Component("Tournaments")]
public sealed class GetLineageRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require a ULID tournament ID")]
    [InlineData(SetLineageAmountsRequestFactory.ValidTournamentId, true)]
    [InlineData("abc", false)]
    public void Validate_ShouldRequireUlid(string id, bool expected)
    {
        // Arrange
        var request = new GetLineageRequest { TournamentId = id };

        // Act
        var result = new GetLineageRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(expected);
    }
}
