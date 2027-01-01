using Microsoft.Extensions.Time.Testing;

using Neba.Api.Email;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Email;

[UnitTest]
[Component("Email")]
public sealed class EmailLayoutTests
{
    [Fact(DisplayName = "Wrap should default the logo and footer link to the production domain when no website base URL is given")]
    public void Wrap_ShouldDefaultLogoAndFooterLinkToProductionDomain_WhenNoWebsiteBaseUrlGiven()
    {
        // Arrange & Act
        var html = EmailLayout.Wrap("<p>body</p>");

        // Assert
        html.ShouldContain("src=\"https://bowlneba.com/images/neba-logo.png\"");
        html.ShouldContain("href=\"https://bowlneba.com\"");
    }

    [Fact(DisplayName = "Wrap should use the given website base URL for the logo and footer link")]
    public void Wrap_ShouldUseGivenWebsiteBaseUrlForLogoAndFooterLink()
    {
        // Arrange
        const string websiteBaseUrl = "https://preview.bowlneba.com";

        // Act
        var html = EmailLayout.Wrap("<p>body</p>", websiteBaseUrl);

        // Assert
        html.ShouldContain($"src=\"{websiteBaseUrl}/images/neba-logo.png\"");
        html.ShouldContain($"href=\"{websiteBaseUrl}\"");
        html.ShouldNotContain("https://bowlneba.com/images/neba-logo.png");
    }

    [Fact(DisplayName = "Wrap should embed the given inner HTML body")]
    public void Wrap_ShouldEmbedGivenInnerHtmlBody()
    {
        // Arrange
        const string innerHtml = "<h1>Test Content</h1>";

        // Act
        var html = EmailLayout.Wrap(innerHtml);

        // Assert
        html.ShouldContain(innerHtml);
    }

    [Fact(DisplayName = "Wrap should date the footer by the Eastern year")]
    public void Wrap_ShouldUseEasternYear_WhenUtcIsAlreadyNextYear()
    {
        // Arrange
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero));

        // Act
        var html = EmailLayout.Wrap("<p>body</p>", clock: clock);

        // Assert
        html.ShouldContain("&copy; 2026 New England");
    }
}
