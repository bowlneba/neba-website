using Neba.Api.Features.Tournaments.MakeLineageOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.MakeLineageOfficial;

[UnitTest]
[Component("Tournaments")]
public sealed class MakeLineageOfficialRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require a ULID tournament ID")]
    [InlineData(SetLineageAmountsRequestFactory.ValidTournamentId, true)]
    [InlineData("abc", false)]
    public void Validate_ShouldRequireUlid(string id, bool expected)
    {
        // Arrange
        var request = MakeLineageOfficialRequestFactory.Create(tournamentId: id);

        // Act
        var result = new MakeLineageOfficialRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(expected);
    }
}
