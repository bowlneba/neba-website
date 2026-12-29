using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments")]
public sealed class ArtifactTextTests
{
    [Theory(DisplayName = "TypeAndSize should name the type and give the size in KB or MB")]
    [InlineData("application/pdf", 319_488, "PDF, 312 KB", TestDisplayName = "PDF")]
    [InlineData("application/msword", 100, "Word, 1 KB", TestDisplayName = "Never 0 KB")]
    [InlineData("application/vnd.ms-excel", 1_048_576, "Excel, 1 MB", TestDisplayName = "One MB")]
    [InlineData("image/jpeg", 2_621_440, "JPEG, 2.5 MB", TestDisplayName = "MB with a decimal")]
    [InlineData("text/plain", 2048, "File, 2 KB", TestDisplayName = "Unknown type")]
    public void TypeAndSize_ShouldDescribeTheFile(string contentType, long bytes, string expected)
    {
        // Arrange
        var artifact = TournamentArtifactResponseFactory.Create(contentType: contentType, sizeInBytes: bytes);

        // Act
        var text = ArtifactText.TypeAndSize(artifact);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "Icon should follow the content type")]
    [InlineData("application/pdf", "description", TestDisplayName = "PDF")]
    [InlineData("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "table", TestDisplayName = "Excel")]
    [InlineData("image/webp", "image", TestDisplayName = "Image")]
    public void Icon_ShouldFollowContentType(string contentType, string expected)
    {
        // Arrange

        // Act
        var icon = ArtifactText.Icon(contentType);

        // Assert
        icon.ShouldBe(expected);
    }
}
