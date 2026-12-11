using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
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
}
