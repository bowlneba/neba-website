using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Detail.SidePrizeFunds")]
public sealed class SidePrizeFundTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "The notice should name the fund, its total, each place and where the money came from")]
    public void Notice_ShouldShowTheFund()
    {
        // Arrange
        var fund = SidePrizeFundViewModelFactory.Create();

        // Act
        var cut = _ctx.Render<SidePrizeFundNotice>(p => p.Add(c => c.Fund, fund));

        // Assert
        cut.Find("h2").TextContent.ShouldBe(SidePrizeFundViewModelFactory.ValidName);
        cut.Find(".purse__amount").TextContent.ShouldBe("$1,300");
        cut.FindAll(".purse__places li").Select(li => li.TextContent).ShouldBe(["1st $550", "2nd $350", "3rd $200"]);
        cut.Find("a").GetAttribute("href").ShouldBe("/sponsors/sample-pro-shop");
        cut.Find(".fund-sources").TextContent.ShouldContain("NEBA $300");
    }

    [Fact(DisplayName = "Bowlers sharing a place should show on one row with their money added together")]
    public void Results_ShouldCombineATie()
    {
        // Arrange
        var fund = SidePrizeFundViewModelFactory.Create(winners:
        [
            TournamentResultViewModelFactory.Create(bowlerName: "Jordan Example", place: 2, prizeMoney: 275m),
            TournamentResultViewModelFactory.Create(bowlerName: "Casey Placeholder", place: 2, prizeMoney: 275m)
        ]);

        // Act
        var cut = _ctx.Render<SidePrizeFundResults>(p => p.Add(c => c.Fund, fund));

        // Assert
        var row = cut.FindAll("tbody tr").ShouldHaveSingleItem();
        row.QuerySelectorAll("div").Select(d => d.TextContent).ShouldBe(["Jordan Example", "Casey Placeholder"]);
        row.QuerySelector(".results-table__prize--gold")!.TextContent.ShouldBe("$550");
    }
}
