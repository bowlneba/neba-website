using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.UploadTournamentArtifactFile;

[UnitTest]
[Component("Tournaments")]
public sealed class UploadTournamentArtifactFileRequestValidatorTests
{
    [Theory(DisplayName = "Validate should check the file's type and size")]
    [InlineData("application/pdf", 26_214_400L, true, TestDisplayName = "PDF at 25 MB")]
    [InlineData("application/pdf", 26_214_401L, false, TestDisplayName = "Over 25 MB")]
    [InlineData("text/html", 10L, false, TestDisplayName = "Web page")]
    public void Validate_ShouldCheckTypeAndSize(string contentType, long length, bool expected)
    {
        // Arrange
        var request = new UploadTournamentArtifactFileRequest
        {
            File = new FormFile(Stream.Null, 0, length, "File", "file")
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            }
        };

        // Act
        var result = new UploadTournamentArtifactFileRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(expected);
    }

#nullable disable
    [Fact(DisplayName = "Validate should require a file and say only that")]
    public void Validate_ShouldFail_WhenFileIsMissing()
    {
        // Arrange
        var request = new UploadTournamentArtifactFileRequest { File = null };

        // Act
        var result = new UploadTournamentArtifactFileRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("UploadTournamentArtifactFile.FileRequired");
    }
#nullable enable
}