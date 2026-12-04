using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Users;

namespace Neba.Website.Tests.Management.Users;

[UnitTest]
[Component("Website.Management.Users.UsersModule")]
public sealed class UsersModuleTests
{
    [Theory(DisplayName = "The list's address should carry only what differs from the plain list")]
    [InlineData(null, 1, "/management/users", TestDisplayName = "Everyone")]
    [InlineData(null, 3, "/management/users?page=3", TestDisplayName = "A page")]
    [InlineData("invited", 1, "/management/users?status=invited", TestDisplayName = "Invited")]
    [InlineData("invited", 2, "/management/users?status=invited&page=2", TestDisplayName = "A page of invited")]
    public void Href_ShouldBuildAddress_FromStatusAndPage(string? status, int page, string expected)
    {
        // Arrange
        // Act
        var href = UsersModule.Href(status, page);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "An edit address should escape the user's ID")]
    public void EditHref_ShouldEscapeId()
    {
        // Arrange
        // Act
        var href = UsersModule.EditHref("a/b?c");

        // Assert
        href.ShouldBe("/management/users/a%2Fb%3Fc/edit");
    }
}
