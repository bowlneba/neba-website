using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account;

namespace Neba.Website.Tests.Account;

[UnitTest]
[Component("Website.Account.ReturnUrlValidator")]
public sealed class ReturnUrlValidatorTests
{
    [Theory(DisplayName = "Should reject unsafe return URLs and fall back to root")]
    [InlineData(null, TestDisplayName = "Null returns root")]
    [InlineData("", TestDisplayName = "Empty string returns root")]
    [InlineData("   ", TestDisplayName = "Whitespace returns root")]
    [InlineData("//evil.com", TestDisplayName = "Protocol-relative URL is rejected")]
    [InlineData("/\\evil.com", TestDisplayName = "Backslash-based bypass /\\evil.com is rejected")]
    [InlineData("\\/evil.com", TestDisplayName = "Backslash-based bypass \\/evil.com is rejected")]
    [InlineData("/path\\..\\evil.com", TestDisplayName = "Backslash in path segment is rejected")]
    [InlineData("https://evil.com", TestDisplayName = "Absolute URL is rejected")]
    [InlineData("evil.com", TestDisplayName = "URL without leading slash is rejected")]
    [InlineData("/\t/evil.com", TestDisplayName = "Tab that browsers strip to //evil.com is rejected")]
    [InlineData("/\r/evil.com", TestDisplayName = "Carriage return that browsers strip to //evil.com is rejected")]
    [InlineData("/\n/evil.com", TestDisplayName = "Line feed that browsers strip to //evil.com is rejected")]
    [InlineData("/tournaments\0", TestDisplayName = "Other control character is rejected")]
    public void GetSafeReturnUrl_ShouldReturnRoot_WhenUrlIsUnsafe(string? input)
    {
        // Arrange
        // Act
        var result = ReturnUrlValidator.GetSafeReturnUrl(input);

        // Assert
        result.ShouldBe("/");
    }

    [Theory(DisplayName = "Should accept relative in-app paths")]
    [InlineData("/", TestDisplayName = "Root path")]
    [InlineData("/tournaments", TestDisplayName = "Simple relative path")]
    [InlineData("/tournaments/2026?season=1", TestDisplayName = "Relative path with query string")]
    public void GetSafeReturnUrl_ShouldReturnGivenUrl_WhenUrlIsSafe(string input)
    {
        // Arrange
        // Act
        var result = ReturnUrlValidator.GetSafeReturnUrl(input);

        // Assert
        result.ShouldBe(input);
    }

    [Theory(DisplayName = "Cancel should keep a public address, and leave one that needs sign-in")]
    [InlineData("/tournaments", "/tournaments", TestDisplayName = "A public address")]
    [InlineData("/tournaments/2026?season=1", "/tournaments/2026?season=1", TestDisplayName = "A public address with a query")]
    [InlineData("/management", "/", TestDisplayName = "Portal Home")]
    [InlineData("/management/filing?year=2026", "/", TestDisplayName = "A portal page with a query")]
    [InlineData("/management?x=1", "/", TestDisplayName = "Portal Home with a query")]
    [InlineData("/Management/filing", "/", TestDisplayName = "A portal address in another letter case")]
    [InlineData("/account/change-password", "/", TestDisplayName = "An account page")]
    [InlineData("/management-team", "/management-team", TestDisplayName = "A public address that starts like the portal")]
    [InlineData("https://evil.com", "/", TestDisplayName = "Another site")]
    [InlineData("/\t/evil.com", "/", TestDisplayName = "Another site hidden by a tab")]
    [InlineData(null, "/", TestDisplayName = "No address")]
    public void GetCancelUrl_ShouldLeaveAddress_WhenItNeedsSignIn(string? input, string expected)
    {
        // Arrange
        // Act
        var result = ReturnUrlValidator.GetCancelUrl(input);

        // Assert
        result.ShouldBe(expected);
    }
}