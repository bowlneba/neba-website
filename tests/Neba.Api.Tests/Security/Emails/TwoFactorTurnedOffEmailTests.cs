using Neba.Api.Security.Emails;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.Emails;

[UnitTest]
[Component("Email")]
public sealed class TwoFactorTurnedOffEmailTests
{
    [Fact(DisplayName = "ToHtmlBody should tell the owner what happened")]
    public void ToHtmlBody_ShouldStateWhatHappened()
    {
        // Arrange
        var email = new TwoFactorTurnedOffEmail("https://www.bowlneba.com");

        // Act
        var html = email.ToHtmlBody();

        // Assert
        html.ShouldContain("Two-factor sign-in is off");
    }

    [Fact(DisplayName = "ToHtmlBody should link to the forgot-password page on the website")]
    public void ToHtmlBody_ShouldLinkToForgotPasswordPage()
    {
        // Arrange
        var email = new TwoFactorTurnedOffEmail("https://www.bowlneba.com");

        // Act
        var html = email.ToHtmlBody();

        // Assert
        html.ShouldContain("href=\"https://www.bowlneba.com/account/forgot-password\"");
    }

    [Fact(DisplayName = "ToHtmlBody should link to the two-factor page on the website")]
    public void ToHtmlBody_ShouldLinkToTwoFactorPage()
    {
        // Arrange
        var email = new TwoFactorTurnedOffEmail("https://www.bowlneba.com");

        // Act
        var html = email.ToHtmlBody();

        // Assert
        html.ShouldContain("href=\"https://www.bowlneba.com/account/two-factor\"");
    }

    [Fact(DisplayName = "ToHtmlBody should HTML-encode its links")]
    public void ToHtmlBody_ShouldHtmlEncodeLinks()
    {
        // Arrange
        var email = new TwoFactorTurnedOffEmail("https://www.bowlneba.com/?a=1&b=2");

        // Act
        var html = email.ToHtmlBody();

        // Assert
        html.ShouldContain("?a=1&amp;b=2/account/forgot-password");
        html.ShouldNotContain("?a=1&b=2/account/forgot-password");
    }
}