using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;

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
}
