using Neba.Api.Features.Tournaments.PrintLineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.PrintLineage;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintLineageRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require a ULID tournament ID")]
    [InlineData(SetLineageAmountsRequestFactory.ValidTournamentId, true)]
    [InlineData("abc", false)]
    public void Validate_ShouldRequireUlid(string id, bool expected)
    {
        // Arrange
        var request = new PrintLineageRequest { TournamentId = id };

        // Act
        var result = new PrintLineageRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(expected);
    }
}
