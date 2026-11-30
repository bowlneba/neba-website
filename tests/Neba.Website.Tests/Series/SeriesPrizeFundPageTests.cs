using System.Net;

using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesPrizeFundPageTests : IDisposable
{
    private readonly SeriesPrizeFundHost _host = new();

    public void Dispose() => _host.Dispose();

    private void SetupFund(int? finalistCount = 4, int expected = 8)
    {
        _host.SetupSeries();
        _host.SetupFund(PrizeFundResponseFactory.Create(
            expectedPositionCount: expected,
            finalistCount: finalistCount,
            positions:
            [
                PrizeFundRowResponseFactory.Create(1, 1000m),
                PrizeFundRowResponseFactory.Create(5, 200m, SavedPayoutResponseFactory.Create(bowlerName: "Pat Plain", amount: 175m)),
            ]));
    }

    private static string Value(IRenderedComponent<Neba.Website.Server.Series.SeriesPrizeFund> cut, string position)
        => cut.Find($"input[aria-label='Amount for {position}']").GetAttribute("value")!;

    [Fact(DisplayName = "Should offer one row per expected position, filled where an amount is set, with who was paid")]
    public void Load_ShouldShowRows()
    {
        // Arrange
        SetupFund();

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("tbody tr").Count.ShouldBe(8);
        Value(cut, "1st").ShouldBe("1000");
        Value(cut, "2nd").ShouldBeEmpty();
        Value(cut, "5th").ShouldBe("200");
        cut.Markup.ShouldContain("Pat Plain");
        cut.Markup.ShouldContain("Paid $175");
        cut.Find("[data-testid='prize-fund-sum']").TextContent.ShouldBe("2 of 8 set, $1,200");
        cut.Markup.ShouldContain("Spring Series");
    }

    [Fact(DisplayName = "Should warn about positions with no amount below the highest one set, and update as amounts are typed")]
    public async Task Gaps_ShouldWarn()
    {
        // Arrange
        SetupFund();
        var cut = _host.Render();
        var before = cut.Find("[data-testid='prize-fund-gaps']").TextContent;

        // Act
        await cut.Find("input[aria-label='Amount for 3rd']").InputAsync("100");
        var after = cut.Find("[data-testid='prize-fund-gaps']").TextContent;
        await cut.Find("input[aria-label='Amount for 2nd']").InputAsync("500");
        await cut.Find("input[aria-label='Amount for 4th']").InputAsync("50");

        // Assert
        before.ShouldContain("No amount for 2nd to 4th. A gap shows as TBA");
        after.ShouldContain("No amount for 2nd, 4th.");
        cut.FindAll("[data-testid='prize-fund-gaps']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should group finalists apart from the positions the Placement Round pays")]
    public void Load_ShouldGroupByPayingStep()
    {
        // Arrange
        SetupFund();

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(".prize-fund__group").Select(h => h.TextContent)
            .ShouldBe(["Finalists, paid when the Finale is Official", "Paid when the Placement round is Official"]);
    }

    [Fact(DisplayName = "Should show one table with no group headings when the Series has no Finale")]
    public void Load_ShouldNotGroup_WithoutFinale()
    {
        // Arrange
        SetupFund(finalistCount: null);

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(".prize-fund__group").ShouldBeEmpty();
        cut.FindAll("table").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Add position should add a row, flagged as beyond the Placement field")]
    public void AddPosition_ShouldAddRow()
    {
        // Arrange
        SetupFund();
        var cut = _host.Render();

        // Act
        cut.Find(".prize-fund__add").Click();

        // Assert
        cut.FindAll("tbody tr").Count.ShouldBe(9);
        cut.Markup.ShouldContain("Beyond the Placement field; ignored.");
    }

    [Fact(DisplayName = "Should say there are no positions before any can be offered")]
    public void Load_ShouldSayNoPositions()
    {
        // Arrange
        _host.SetupSeries();
        _host.SetupFund(PrizeFundResponseFactory.Create(expectedPositionCount: 0, positions: []));

        // Act
        var cut = _host.Render();

        // Assert
        cut.Markup.ShouldContain("No positions yet.");
    }

    [Fact(DisplayName = "Should say the Series doesn't exist for a 404")]
    public void Load_ShouldShowNotFound()
    {
        // Arrange
        _host.SetupSeriesStatus(HttpStatusCode.NotFound);

        // Act
        var cut = _host.Render();

        // Assert
        cut.Markup.ShouldContain("This Series doesn't exist.");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should offer Retry when the load fails")]
    public void Load_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        _host.SetupSeriesStatus(HttpStatusCode.InternalServerError);

        // Act
        var cut = _host.Render();

        // Assert
        cut.Markup.ShouldContain("Unable to load the prize fund");
        cut.FindAll("button").ShouldContain(b => b.TextContent.Trim() == "Retry");
    }

    [Fact(DisplayName = "Should show the permission message and call nothing for a visitor who may not manage payouts")]
    public void Load_ShouldNotCallTheApi_WithoutPermission()
    {
        // Arrange
        _host.Auth.SetPolicies(); // signed in, with no policy

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find("p.neba-content-wrapper").TextContent.ShouldContain("permission to manage this prize fund");
        _host.Api.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Should offer Retry when only the prize fund fails to load")]
    public void Load_ShouldOfferRetry_WhenTheFundFails()
    {
        // Arrange
        _host.SetupSeries();
        _host.SetupFundStatus(HttpStatusCode.InternalServerError);

        // Act
        var cut = _host.Render();

        // Assert
        cut.Markup.ShouldContain("Unable to load the prize fund");
        cut.FindAll("button").ShouldContain(b => b.TextContent.Trim() == "Retry");
    }
}