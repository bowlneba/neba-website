using Neba.Api.Features.Tournaments.PrintFinalsReport;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.PrintFinalsReport;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintFinalsReportRequestValidatorTests
{
    [Theory(DisplayName = "The ID must be a ULID and the round from 2 to 64")]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", null, true)]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", 2, true)]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", 64, true)]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", 1, false)]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", 65, false)]
    [InlineData("", null, false)]
    [InlineData("short", null, false)]
    public void Validate_ShouldCheckShape(string id, int? round, bool valid)
    {
        // Arrange
        var request = new PrintFinalsReportRequest { TournamentId = id, Report = "cut-sheet", Round = round };

        // Act
        var result = new PrintFinalsReportRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
