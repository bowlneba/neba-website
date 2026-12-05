using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Components;
using Neba.Website.Tests.Account.TwoFactor;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.TwoFactorRequiredNotice")]
public sealed class TwoFactorRequiredNoticeTests : IDisposable
{
    private const string SignInHref = "/account/login?ReturnUrl=%2Ffilings%3Fyear%3D2026";

    private TwoFactorPageHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A session that used a code should see nothing and cause no call")]
    public void Render_ShouldShowNothing_WhenSignedInWithCode()
    {
        // Arrange
        _host.Dispose();
        _host = new TwoFactorPageHost(signedInWithCode: true);

        // Act
        var cut = Render();

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
        _host.Api.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Two-factor off should explain why and link to setting it up")]
    public void Render_ShouldOfferSetup_WhenOff()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.CreateOff());

        // Act
        var cut = Render();

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Filing needs two-factor sign-in");
        var link = cut.Find("a.neba-btn");
        link.GetAttribute("href").ShouldBe("/account/two-factor");
        link.GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Two-factor on should offer to sign in again and come back here")]
    public void Render_ShouldOfferSignInAgain_WhenOn()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Sign in again to file");
        cut.Find("a.neba-btn").GetAttribute("href").ShouldBe(SignInHref);
    }

    [Fact(DisplayName = "A failed check should say so and give both links")]
    public void Render_ShouldGiveBothLinks_WhenStatusFails()
    {
        // Arrange
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<GetTwoFactorStatusResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = Render();

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Filing needs a two-factor session");
        cut.FindAll("a").Select(link => link.GetAttribute("href")).ShouldBe(["/account/two-factor", SignInHref]);
    }

    [Fact(DisplayName = "Should show a skeleton while the status loads")]
    public void Render_ShouldShowSkeleton_WhileLoading()
    {
        // Arrange
        var answer = new TaskCompletionSource<Refit.IApiResponse<GetTwoFactorStatusResponse>>();
        _host.Api.Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>())).Returns(answer.Task);

        // Act
        var cut = Render();

        // Assert
        cut.WaitForAssertion(() => cut.Find("[aria-busy=true]").GetAttribute("aria-label").ShouldBe("Checking two-factor sign-in"));
    }

    private void SetUpStatus(GetTwoFactorStatusResponse status)
        => _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(status));

    private IRenderedComponent<TwoFactorRequiredNotice> Render()
    {
        _host.Ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/filings?year=2026");

        return _host.Ctx.Render<TwoFactorRequiredNotice>(parameters => parameters
            .Add(notice => notice.Activity, "Filing")
            .Add(notice => notice.Verb, "file"));
    }
}