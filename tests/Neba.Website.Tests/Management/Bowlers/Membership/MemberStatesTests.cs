using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;
using Neba.Website.Server.Management.Bowlers.Membership;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MemberStatesTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should show each state with a bar against the largest")]
    public void Render_ShouldShowRowsAndBarWidths()
    {
        // Arrange

        // Act
        var cut = _ctx.Render<MemberStates>(p => p.Add(x => x.States,
        [
            MemberStateResponseFactory.Create(state: "MA", count: 1200),
            MemberStateResponseFactory.Create(state: "CT", count: 400),
            MemberStateResponseFactory.Create(state: "VT", count: 0)
        ]));

        // Assert
        cut.FindAll("li b").Select(cell => cell.TextContent).ShouldBe(["1,200", "400", "0"]);
        cut.FindAll("li i").Select(bar => bar.GetAttribute("style")).ShouldBe(["width: 100%", "width: 33.33%", "width: 0%"]);
    }

    [Fact(DisplayName = "Should say there are no members when there are no rows")]
    public void Render_ShouldSayEmpty()
    {
        // Arrange

        // Act
        var cut = _ctx.Render<MemberStates>(p => p.Add(x => x.States, []));

        // Assert
        cut.Find("p").TextContent.ShouldBe("No members to show.");
        cut.FindAll("li").ShouldBeEmpty();
    }
}
