using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentArtifactFilesTests
{
    [Theory(DisplayName = "ExtensionFor should follow the content type")]
    [InlineData("application/pdf", ".pdf", TestDisplayName = "PDF")]
    [InlineData("application/msword", ".doc", TestDisplayName = "Word 97")]
    [InlineData("application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx", TestDisplayName = "Word")]
    [InlineData("application/vnd.ms-excel", ".xls", TestDisplayName = "Excel 97")]
    [InlineData("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx", TestDisplayName = "Excel")]
    [InlineData("image/jpeg", ".jpg", TestDisplayName = "JPEG")]
    [InlineData("image/png", ".png", TestDisplayName = "PNG")]
    [InlineData("image/webp", ".webp", TestDisplayName = "WebP")]
    [InlineData("image/gif", ".gif", TestDisplayName = "GIF")]
    [InlineData("text/html", "", TestDisplayName = "Anything else has none")]
    public void ExtensionFor_ShouldMapContentType(string contentType, string expected)
    {
        // Arrange

        // Act
        var extension = TournamentArtifactFiles.ExtensionFor(contentType);

        // Assert
        extension.ShouldBe(expected);
    }

    [Theory(DisplayName = "IsArtifactUpload should accept only an allowed file the artifact upload staged")]
    [InlineData("bowlneba-private", "uploads/tournaments/artifacts/a.pdf", "application/pdf", true, TestDisplayName = "Good file")]
    [InlineData("bowlneba-public", "uploads/tournaments/artifacts/a.pdf", "application/pdf", false, TestDisplayName = "Wrong container")]
    [InlineData("bowlneba-private", "uploads/news/attachments/a.pdf", "application/pdf", false, TestDisplayName = "Wrong folder")]
    [InlineData("bowlneba-private", "uploads/tournaments/artifacts/a.html", "text/html", false, TestDisplayName = "Wrong content type")]
    public void IsArtifactUpload_ShouldCheckContainerFolderAndType(string container, string path, string contentType, bool expected)
    {
        // Arrange
        var file = TournamentArtifactFactory.CreateFile(container, path, contentType);

        // Act
        var result = TournamentArtifactFiles.IsArtifactUpload(file);

        // Assert
        result.ShouldBe(expected);
    }
}
