using System.Net;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Help;

namespace Neba.Website.Tests.Help;

[UnitTest]
[Component("Website.Help.HelpImageEndpoints")]
public sealed class HelpImageEndpointsTests
{
    [Fact(DisplayName = "Should return NotFound when no embedded image matches the doc/file")]
    public void GetImage_ShouldReturnNotFound_WhenResourceDoesNotExist()
    {
        // Act
        var result = HelpImageEndpoints.GetImage("no-such-doc", "no-such-file.png");

        // Assert
        result.ShouldBeOfType<NotFound>();
    }

    [Fact(DisplayName = "Should return the embedded image with the matching content type when it exists")]
    public void GetImage_ShouldReturnFileWithPngContentType_WhenResourceExists()
    {
        // Act
        var result = HelpImageEndpoints.GetImage("create-sponsor", "sponsors-list-fab.png");

        // Assert
        var fileResult = result.ShouldBeOfType<FileStreamHttpResult>();
        fileResult.ContentType.ShouldBe("image/png");
    }

    [Theory(DisplayName = "Only the pictures of the public page's help should load without signing in")]
    [InlineData("/help/images/find-your-lane/list.png", HttpStatusCode.OK, TestDisplayName = "Find your lane")]
    [InlineData("/help/images/squad-scores/list.png", HttpStatusCode.OK, TestDisplayName = "Squad scores")]
    [InlineData("/help/images/create-sponsor/sponsors-list-fab.png", HttpStatusCode.Unauthorized, TestDisplayName = "Another document")]
    public async Task MapHelpImageEndpoints_ShouldAllowAnonymousOnlyForPublicPages(string path, HttpStatusCode expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Services.AddAuthentication("Nobody")
            .AddScheme<AuthenticationSchemeOptions, NobodySignedIn>("Nobody", configureOptions: null);
        builder.Services.AddAuthorization();
        await using var app = builder.Build();
        app.MapHelpImageEndpoints();
        await app.StartAsync(ct);
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        // Act
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), ct);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    private sealed class NobodySignedIn(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            => Task.FromResult(AuthenticateResult.NoResult());
    }

    [Theory(DisplayName = "Should map known file extensions to their content type")]
    [InlineData("screenshot.png", "image/png")]
    [InlineData("SCREENSHOT.PNG", "image/png")]
    [InlineData("photo.jpg", "image/jpeg")]
    [InlineData("photo.jpeg", "image/jpeg")]
    [InlineData("photo.JPG", "image/jpeg")]
    [InlineData("animation.gif", "image/gif")]
    [InlineData("icon.svg", "image/svg+xml")]
    [InlineData("document.pdf", "application/octet-stream")]
    [InlineData("no-extension", "application/octet-stream")]
    public void GetContentType_ShouldReturnExpectedMimeType_ForFileName(string fileName, string expectedContentType)
    {
        // Act
        var contentType = HelpImageEndpoints.GetContentType(fileName);

        // Assert
        contentType.ShouldBe(expectedContentType);
    }
}