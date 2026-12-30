using Neba.Api.Features.Tournaments.SaveFinalsReport;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.SaveFinalsReport;

[UnitTest]
[Component("Tournaments")]
public sealed class SaveFinalsReportRequestValidatorTests
{
    [Theory(DisplayName = "The ID must be a ULID")]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", true)]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2U", false)]
    [InlineData("", false)]
    [InlineData("short", false)]
    public void Validate_ShouldCheckShape(string id, bool valid)
    {
        // Arrange
        var request = new SaveFinalsReportRequest { TournamentId = id, Report = "cut-sheet" };

        // Act
        var result = new SaveFinalsReportRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
