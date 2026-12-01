using Neba.TestFactory.Attributes;
using Neba.Website.Server.Layout;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.WebsiteVersion")]
public sealed class WebsiteVersionTests
{
    [Fact(DisplayName = "Should be the release number alone, without the commit the build appends")]
    public void Current_ShouldBeReleaseNumber_WhenBuilt()
    {
        // Arrange
        // Act
        var version = WebsiteVersion.Current;

        // Assert
        version.ShouldMatch(@"^\d+\.\d+\.\d+$");
    }
}