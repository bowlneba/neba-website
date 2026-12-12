using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Account.TwoFactor;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.TwoFactorRequiredNotice")]
public sealed class TwoFactorRequiredNoticeTests : IDisposable
{
    private TwoFactorPageHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Two-factor off should explain why and link to setting it up")]
    public void Render_ShouldOfferSetup_WhenOff()
    {
        // Arrange
        var status = GetTwoFactorStatusResponseFactory.CreateOff();

        // Act
        var cut = Render(status);

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Filing needs two-factor sign-in");
        cut.Find("p").TextContent.ShouldBe("Turn it on, then enter a code to file.");
        var link = cut.Find("a.neba-btn");
        link.GetAttribute("href").ShouldBe("/account/two-factor");
        link.GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Two-factor on should show nothing, because the gate asks for a code instead")]
    public void Render_ShouldShowNothing_WhenTwoFactorIsOn()
    {
        // Arrange
        var status = GetTwoFactorStatusResponseFactory.Create();

        // Act
        var cut = Render(status);

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A session that signed in with a code should still see the set-up notice when two-factor is off")]
    public void Render_ShouldNotReadClaims_WhenSessionHasMfa()
    {
        // Arrange
        _host.Dispose();
        _host = new TwoFactorPageHost(signedInWithCode: true);
        var status = GetTwoFactorStatusResponseFactory.CreateOff();

        // Act
        var cut = Render(status);

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Filing needs two-factor sign-in");
    }

    [Fact(DisplayName = "A status that could not be read should say so and link to the settings only")]
    public void Render_ShouldLinkToSettings_WhenStatusIsUnknown()
    {
        // Arrange & Act
        var cut = Render(status: null);

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Filing needs a two-factor session");
        cut.FindAll("a").Select(link => link.GetAttribute("href")).ShouldBe(["/account/two-factor"]);
    }

    [Fact(DisplayName = "Should show a skeleton while the status loads")]
    public void Render_ShouldShowSkeleton_WhileLoading()
    {
        // Arrange & Act
        var cut = Render(status: null, isLoading: true);

        // Assert
        cut.WaitForAssertion(() => cut.Find("[aria-busy=true]").GetAttribute("aria-label").ShouldBe("Checking two-factor sign-in"));
    }

    private IRenderedComponent<TwoFactorRequiredNotice> Render(GetTwoFactorStatusResponse? status, bool isLoading = false)
    {
        _host.Ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/filings?year=2026");

        return _host.Ctx.Render<TwoFactorRequiredNotice>(parameters => parameters
            .Add(notice => notice.Activity, "Filing")
            .Add(notice => notice.Verb, "file")
            .Add(notice => notice.IsLoading, isLoading)
            .Add(notice => notice.Status, status));
    }
}