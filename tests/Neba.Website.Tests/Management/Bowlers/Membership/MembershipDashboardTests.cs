using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;
using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.Api.Contracts.Memberships.ListNonRenewals;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipDashboardTests : IDisposable
{
    private readonly MembershipHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Should open on the current year with the total, comparison and states")]
    public void Render_ShouldShowCurrentYear_ByDefault()
    {
        // Arrange

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find(MembershipHost.YearPicker).GetAttribute("value").ShouldBe("2026");
        cut.Find(MembershipHost.Figure).TextContent.ShouldContain("987");
        cut.Find(MembershipHost.Figure).TextContent.ShouldContain("35 ahead of 2025 on the same date");
        cut.Find(".states li b").TextContent.ShouldBe("312");
        _host.CountCalls.ShouldHaveSingleItem().Year.ShouldBe(2026);
        _host.Navigation.Uri.ShouldEndWith("/management/membership");
    }

    [Fact(DisplayName = "Should pass the excluded types from the address, dropping codes that are not yearly types")]
    public void Render_ShouldPassExcludedTypes()
    {
        // Arrange

        // Act
        _host.Render("?excludeType=NEW&excludeType=GUEST&excludeType=nope");

        // Assert
        _host.CountCalls.ShouldHaveSingleItem().Excluded.ShouldBe([MembershipType.New.Value]);
    }

    [Fact(DisplayName = "Unticking a type should change the address")]
    public async Task ChangeType_ShouldNavigate()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await cut.FindAll("input[type=checkbox]")[0].ChangeAsync(new ChangeEventArgs { Value = false });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/membership?year=2026&excludeType=NEW");
    }

    [Fact(DisplayName = "Picking a year should change the address")]
    public async Task ChangeYear_ShouldNavigate()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await cut.Find(MembershipHost.YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/membership?year=2025");
    }

    [Fact(DisplayName = "Should say there is no such year and offer the current one")]
    public void Render_ShouldSayUnknownYear()
    {
        // Arrange

        // Act
        var cut = _host.Render("?year=1990");

        // Assert
        cut.Find("[role=status] p").TextContent.ShouldBe("There is no membership year 1990.");
        cut.Find("[role=status] a").GetAttribute("href").ShouldBe("/management/membership");
        _host.CountCalls.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should say a year has no memberships yet")]
    public void Render_ShouldSayNoData()
    {
        // Arrange
        _host.SetupCounts((_, _) => _host.Responses.Ok(new MemberCountsResponse
        {
            AsOf = MemberCountsResponseFactory.ValidAsOf,
            Months = [],
            States = []
        }));

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find(".mgmt-state p").TextContent.ShouldBe("No 2026 memberships yet.");
    }

    [Fact(DisplayName = "Failed years should offer a retry that loads the page")]
    public void Retry_ShouldLoadYearsAgain()
    {
        // Arrange
        _host.SetupYearAnswers(
            _host.Responses.Failed<CollectionResponse<MembershipYearResponse>>(HttpStatusCode.BadRequest),
            _host.Responses.Ok(new CollectionResponse<MembershipYearResponse> { Items = MembershipHost.Years() }));
        var cut = _host.Render();
        cut.Find("[role=alert] p").TextContent.ShouldBe("The membership years could not be loaded.");

        // Act
        cut.Find("[role=alert] button").Click();

        // Assert
        cut.Find(MembershipHost.Figure).TextContent.ShouldContain("987");
    }

    [Fact(DisplayName = "Failed counts should offer a retry that loads them")]
    public void Retry_ShouldLoadCountsAgain()
    {
        // Arrange
        var fail = true;
        _host.SetupCounts((_, _) => fail
            ? _host.Responses.Failed<MemberCountsResponse>(HttpStatusCode.BadRequest)
            : _host.Responses.Ok(MemberCountsResponseFactory.Create()));
        var cut = _host.Render();
        cut.Find("[role=alert] p").TextContent.ShouldBe("The member counts could not be loaded.");
        fail = false;

        // Act
        cut.Find("[role=alert] button").Click();

        // Assert
        cut.Find(MembershipHost.Figure).TextContent.ShouldContain("987");
    }

    [Fact(DisplayName = "Should show the top five not renewed with a link to all of them")]
    public void Render_ShouldShowTopNotRenewed()
    {
        // Arrange
        _host.SetupNonRenewals(1047,
            NonRenewalResponseFactory.Create(bowlerId: "a", bowlerName: "Pell, Marcus", tournaments: 7),
            NonRenewalResponseFactory.Create(bowlerId: "b", bowlerName: "Ames, Jo", tournaments: 1));

        // Act
        var cut = _host.Render();

        // Assert
        _host.ListCalls.ShouldHaveSingleItem().ShouldBe((2026, 1, 5));
        cut.FindAll(".lapsed li").Select(row => row.Children.Select(cell => cell.TextContent).ToArray())
            .ShouldBe([["Pell, Marcus", "7 tournaments"], ["Ames, Jo", "1 tournament"]]);
        var link = cut.Find("a.neba-text-link");
        link.TextContent.ShouldBe("All 1,047 not renewed");
        link.GetAttribute("href").ShouldBe("/management/membership/not-renewed?year=2026");
    }

    [Fact(DisplayName = "Should say why nobody is on the not renewed panel")]
    public void Render_ShouldSayNobodyToList()
    {
        // Arrange
        _host.SetupNonRenewals(0);

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find("[aria-labelledby=not-renewed-heading]").TextContent
            .ShouldContain("Everyone who bowled 3 or more tournaments in 2025 has renewed.");
    }

    [Theory(DisplayName = "The first season panel should word its counts")]
    [InlineData(84, 51, "51 have bowled 2 or more tournaments.", TestDisplayName = "Several")]
    [InlineData(1, 1, "1 has bowled 2 or more tournaments.", TestDisplayName = "One")]
    [InlineData(84, null, "No 2026 tournament statistics yet.", TestDisplayName = "No statistics")]
    [InlineData(0, null, "No new members in 2026 yet.", TestDisplayName = "None new")]
    public void Render_ShouldWordFirstSeason(int newMembers, int? returned, string expected)
    {
        // Arrange
        _host.SetupFirstSeason(_ => _host.Responses.Ok(new FirstSeasonCountsResponse
        {
            NewMembers = newMembers,
            BowledTwoOrMore = returned
        }));

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find("[aria-labelledby=first-season-heading] p:last-child").TextContent.ShouldBe(expected);
    }

    [Fact(DisplayName = "A type change should reload the counts only")]
    public void TypeInAddress_ShouldReloadCountsOnly()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        _host.Navigation.NavigateTo("/management/membership?year=2026&excludeType=NEW");

        // Assert
        cut.WaitForAssertion(() => _host.CountCalls.Count.ShouldBe(2));
        _host.ListCalls.Count.ShouldBe(1);
        _host.FirstSeasonCalls.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A year change should reload every panel")]
    public void YearInAddress_ShouldReloadEverything()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        _host.Navigation.NavigateTo("/management/membership?year=2025");

        // Assert
        cut.WaitForAssertion(() => _host.CountCalls.Count.ShouldBe(2));
        cut.WaitForAssertion(() => _host.ListCalls.Select(call => call.Year).ShouldBe([2026, 2025]));
        cut.WaitForAssertion(() => _host.FirstSeasonCalls.ShouldBe([2026, 2025]));
    }

    [Fact(DisplayName = "A failed not renewed panel should offer a retry")]
    public void Retry_ShouldLoadNotRenewedAgain()
    {
        // Arrange
        var fail = true;
        _host.SetupLists((_, _, _) => fail
            ? _host.Responses.Failed<PaginationResponse<NonRenewalResponse>>(HttpStatusCode.BadRequest)
            : _host.Responses.Ok(Neba.TestFactory.PaginationResponseFactory.Create<NonRenewalResponse>(
                [NonRenewalResponseFactory.Create()], totalItems: 1)));
        var cut = _host.Render();
        cut.Find("[role=alert] p").TextContent.ShouldBe("This list could not be loaded.");
        fail = false;

        // Act
        cut.Find("[role=alert] button").Click();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".lapsed li").Count.ShouldBe(1));
    }

    [Fact(DisplayName = "A failed first season panel should offer a retry")]
    public void Retry_ShouldLoadFirstSeasonAgain()
    {
        // Arrange
        var fail = true;
        _host.SetupFirstSeason(_ => fail
            ? _host.Responses.Failed<FirstSeasonCountsResponse>(HttpStatusCode.BadRequest)
            : _host.Responses.Ok(FirstSeasonCountsResponseFactory.Create()));
        var cut = _host.Render();
        cut.Find("[role=alert] p").TextContent.ShouldBe("These counts could not be loaded.");
        fail = false;

        // Act
        cut.Find("[role=alert] button").Click();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".big").TextContent.ShouldBe("84"));
    }
}
