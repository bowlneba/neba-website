using Neba.Api.Features.Tournaments.ListFinalsReports;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListFinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class ListFinalsReportsRequestValidatorTests
{
    [Theory(DisplayName = "The ID must be a ULID")]
    [InlineData("01JZ8K3M4N5P6Q7R8S9T0V1W2X", true)]
    [InlineData("", false)]
    [InlineData("short", false)]
    public void Validate_ShouldCheckId(string id, bool valid)
    {
        // Arrange
        var request = new ListFinalsReportsRequest { TournamentId = id };

        // Act
        var result = new ListFinalsReportsRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
