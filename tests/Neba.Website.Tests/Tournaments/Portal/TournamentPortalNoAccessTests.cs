using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalNoAccess")]
public sealed class TournamentPortalNoAccessTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public TournamentPortalNoAccessTests()
    {
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TournamentPortalNoAccess> Render(int originalStatusCode)
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IStatusCodeReExecuteFeature>(new StubReExecuteFeature(originalStatusCode));

        return _ctx.Render<TournamentPortalNoAccess>(parameters => parameters.AddCascadingValue<HttpContext>(context));
    }

    private static IEnumerable<string?> Buttons(IRenderedComponent<TournamentPortalNoAccess> cut)
        => cut.FindAll("a.neba-btn").Select(link => link.GetAttribute("href"));

    [Theory(DisplayName = "The tab title should read as a refusal only when the page is one")]
    [InlineData(StatusCodes.Status403Forbidden, "No Access - BowlNEBA", TestDisplayName = "A refusal")]
    [InlineData(StatusCodes.Status500InternalServerError, "Something Went Wrong - BowlNEBA", TestDisplayName = "Another error")]
    public void Render_ShouldTitlePage_ForStatus(int status, string title)
    {
        // Arrange
        // Act
        var cut = Render(status);

        // Assert
        _ctx.Render(cut.FindComponent<PageTitle>().Instance.ChildContent!).Markup.Trim().ShouldBe(title);
    }

    [Fact(DisplayName = "A person with another area should be offered the overview and the tournament's page")]
    public void Render_ShouldOfferOverview_WhenPersonMayOpenPortal()
    {
        // Arrange
        _auth.SetPolicies(TournamentPortal.AccessPolicy);

        // Act
        var cut = Render(StatusCodes.Status403Forbidden);

        // Assert
        cut.FindAll(".no-access").Count.ShouldBe(1);
        Buttons(cut).ShouldBe(["/tournaments/abc/portal", "/tournaments/abc"]);
    }

    [Fact(DisplayName = "A person with no area should be offered the tournament's page alone")]
    public void Render_ShouldOfferTournamentOnly_WhenPersonMayNotOpenPortal()
    {
        // Arrange
        // Act
        var cut = Render(StatusCodes.Status403Forbidden);

        // Assert
        Buttons(cut).ShouldBe(["/tournaments/abc"]);
    }

    [Fact(DisplayName = "With no tournament to go back to, it should offer the list")]
    public void Render_ShouldOfferTournaments_WhenThereIsNoTournament()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<TournamentPortalNoAccess>();

        // Assert
        cut.FindAll(".no-access").Count.ShouldBe(1);
        Buttons(cut).ShouldBe(["/tournaments"]);
    }

    [Fact(DisplayName = "A tournament that does not exist should offer the list alone")]
    public void Render_ShouldOfferTournaments_WhenTournamentIsMissing()
    {
        // Arrange
        _auth.SetPolicies(TournamentPortal.AccessPolicy);
        var context = new DefaultHttpContext();
        context.Features.Set<IStatusCodeReExecuteFeature>(new StubReExecuteFeature(StatusCodes.Status403Forbidden));

        // Act
        var cut = _ctx.Render<TournamentPortalNoAccess>(parameters => parameters
            .AddCascadingValue<HttpContext>(context)
            .Add(page => page.TournamentIsMissing, true));

        // Assert
        Buttons(cut).ShouldBe(["/tournaments"]);
    }

    [Fact(DisplayName = "Should not read as a refusal for any other error status")]
    public void Render_ShouldSaySomethingWentWrong_WhenStatusIsAnotherError()
    {
        // Arrange
        // Act
        var cut = Render(StatusCodes.Status500InternalServerError);

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Something went wrong");
        cut.FindAll(".no-access").ShouldBeEmpty();
    }

    private sealed class StubReExecuteFeature(int originalStatusCode) : IStatusCodeReExecuteFeature
    {
        public int OriginalStatusCode => originalStatusCode;

        public string OriginalPathBase { get; set; } = string.Empty;

        public string OriginalPath { get; set; } = "/tournaments/abc/portal/fines";

        public string? OriginalQueryString { get; set; }
    }
}