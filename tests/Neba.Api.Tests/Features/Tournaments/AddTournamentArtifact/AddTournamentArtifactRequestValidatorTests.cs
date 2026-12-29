using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.AddTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.AddTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class AddTournamentArtifactRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a good request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = AddTournamentArtifactRequestFactory.Create();

        // Act
        var result = new AddTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad tournament ID and a bad artifact")]
    public void Validate_ShouldFail_WhenIdOrArtifactIsInvalid()
    {
        // Arrange
        var request = AddTournamentArtifactRequestFactory.Create(
            tournamentId: "abc", artifact: TournamentArtifactInputFactory.Create(name: ""));

        // Act
        var result = new AddTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.Count.ShouldBe(2);
    }

#nullable disable
    [Theory(DisplayName = "Validate should refuse a file with a missing part or an impossible size")]
    [InlineData(null, "path", "type", 1L, TestDisplayName = "no container")]
    [InlineData("container", null, "type", 1L, TestDisplayName = "no path")]
    [InlineData("container", "path", null, 1L, TestDisplayName = "no content type")]
    [InlineData("container", "path", "type", 0L, TestDisplayName = "empty")]
    [InlineData("container", "path", "type", TournamentArtifactLimits.MaxFileBytes + 1, TestDisplayName = "too large")]
    public void Validate_ShouldFail_WhenFileIsIncomplete(string container, string path, string contentType, long size)
    {
        // Arrange
        var request = AddTournamentArtifactRequestFactory.Create(file: new TournamentArtifactFile
        {
            Container = container,
            Path = path,
            ContentType = contentType,
            SizeInBytes = size
        });

        // Act
        var result = new AddTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem();
    }
#nullable enable

#nullable disable
    [Theory(DisplayName = "Validate should require the artifact and the file")]
    [InlineData(true, "AddTournamentArtifactRequest.ArtifactRequired", TestDisplayName = "no artifact")]
    [InlineData(false, "AddTournamentArtifactRequest.FileRequired", TestDisplayName = "no file")]
    public void Validate_ShouldFail_WhenAPartIsMissing(bool withoutArtifact, string code)
    {
        // Arrange
        var good = AddTournamentArtifactRequestFactory.Create();
        var request = withoutArtifact ? good with { Artifact = null } : good with { File = null };

        // Act
        var result = new AddTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
#nullable enable
}