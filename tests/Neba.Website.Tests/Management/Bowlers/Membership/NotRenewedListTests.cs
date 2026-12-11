using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships.ListNonRenewals;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class NotRenewedListTests : IDisposable
{
    private readonly MembershipHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Should list the current year's first page by default")]
    public void Render_ShouldListCurrentYear()
    {
        // Arrange
        _host.SetupNonRenewals(1, NonRenewalResponseFactory.Create(bowlerName: "Pell, Marcus", tournaments: 7));

        // Act
        var cut = _host.RenderList();

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Not renewed yet, 2026");
        cut.Find(".page-head p").TextContent.ShouldBe("Members in 2025 who bowled 3 or more tournaments");
        cut.FindAll("tbody td").Select(cell => cell.TextContent).ShouldBe(["Pell, Marcus", "7"]);
        cut.Find("a.neba-text-link").GetAttribute("href").ShouldBe("/management/membership?year=2026");
        _host.ListCalls.ShouldHaveSingleItem().ShouldBe((2026, 1, 25));
    }

    [Fact(DisplayName = "Should link the pager to the other pages")]
    public void Render_ShouldLinkPages()
    {
        // Arrange
        _host.SetupNonRenewals(60, NonRenewalResponseFactory.Create());

        // Act
        var cut = _host.RenderList("?year=2026&page=2");

        // Assert
        cut.FindAll("nav a").Select(link => link.GetAttribute("href")).ShouldBe(
        [
            "/management/membership/not-renewed?year=2026",
            "/management/membership/not-renewed?year=2026&page=3"
        ]);
    }

    [Fact(DisplayName = "A page past the last should move to the last without adding history")]
    public void Render_ShouldRedirectPastLastPage()
    {
        // Arrange
        _host.SetupNonRenewals(30, NonRenewalResponseFactory.Create());

        // Act
        var cut = _host.RenderList("?year=2026&page=9");

        // Assert
        cut.WaitForAssertion(() => _host.Navigation.Uri.ShouldEndWith("/management/membership/not-renewed?year=2026&page=2"));
        ((BunitNavigationManager)_host.Navigation).History.First().Options.ReplaceHistoryEntry.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should say why nobody is listed")]
    public void Render_ShouldSayNobodyToList()
    {
        // Arrange
        _host.SetupNonRenewals(0);

        // Act
        var cut = _host.RenderList("?year=2025");

        // Assert
        cut.Find(".mgmt-state p").TextContent.ShouldBe("There are no 2024 memberships to renew.");
    }

    [Fact(DisplayName = "Should say there is no such year without asking for its list")]
    public void Render_ShouldSayUnknownYear()
    {
        // Arrange

        // Act
        var cut = _host.RenderList("?year=1990");

        // Assert
        cut.Find("[role=status] p").TextContent.ShouldBe("There is no membership year 1990.");
        _host.ListCalls.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed list should offer a retry")]
    public void Retry_ShouldLoadAgain()
    {
        // Arrange
        var fail = true;
        _host.SetupLists((_, _, _) => fail
            ? _host.Responses.Failed<PaginationResponse<NonRenewalResponse>>(HttpStatusCode.BadRequest)
            : _host.Responses.Ok(PaginationResponseFactory.Create<NonRenewalResponse>(
                [NonRenewalResponseFactory.Create()], totalItems: 1)));
        var cut = _host.RenderList();
        fail = false;

        // Act
        cut.Find("[role=alert] button").Click();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.ShouldBe(1));
    }
}
