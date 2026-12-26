using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class RegistrationRowTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<RegistrationRow> Render(
        RegistrationViewModel registration, bool isMatch = false, bool isMoved = false)
        => _ctx.Render<RegistrationRow>(parameters => parameters
            .Add(row => row.Registration, registration)
            .Add(row => row.IsMatch, isMatch)
            .Add(row => row.IsMoved, isMoved));

    [Fact(DisplayName = "A paid bowler with nothing to mark should show their letter and name only")]
    public void Render_ShouldShowNoMarks_WhenThereAreNone()
    {
        // Arrange
        var registration = RegistrationViewModelFactory.Create();

        // Act
        var cut = Render(registration);

        // Assert
        cut.FindAll(".tag").ShouldBeEmpty();
        cut.FindAll("img").ShouldBeEmpty();
        cut.FindAll("mark").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every mark should show, each apart from the name for a screen reader")]
    public void Render_ShouldShowEveryMark()
    {
        // Arrange
        var registration = RegistrationViewModelFactory.Create(isPaid: false, boughtMembership: true, isReentry: true, hallOfFame: true);

        // Act
        var cut = Render(registration, isMoved: true);

        // Assert
        cut.FindAll(".tag").Select(tag => tag.TextContent).ShouldBe(["Moved", "Reserved", "Re-entry", "Membership"]);
        cut.Find("img").GetAttribute("alt").ShouldBe("Hall of Fame");
        cut.Find(".who").TextContent.ShouldContain(" Moved Reserved Re-entry Membership");
    }

    [Fact(DisplayName = "A bowler in a side cut should have its color and name on the row")]
    public void Render_ShouldColorTheRow_WhenInASideCut()
    {
        // Arrange
        var registration = RegistrationViewModelFactory.Create(sideCutName: "Women", sideCutColor: "#F9A6D8");

        // Act
        var cut = Render(registration);

        // Assert
        cut.Find("li").ClassList.ShouldContain("in-cut");
        cut.Find("li").GetAttribute("style").ShouldBe("--cut:#F9A6D8");
        cut.FindAll(".tag").Select(tag => tag.TextContent).ShouldBe(["Women"]);
    }

    [Fact(DisplayName = "A bowler whose side cut is unknown should be tagged, with no color")]
    public void Render_ShouldTagTheRow_WhenTheSideCutIsUnknown()
    {
        // Arrange
        var registration = RegistrationViewModelFactory.Create(sideCutUnknown: true);

        // Act
        var cut = Render(registration);

        // Assert
        cut.Find("li").ClassList.ShouldNotContain("in-cut");
        cut.Find("li").HasAttribute("style").ShouldBeFalse();
        cut.FindAll(".tag").Select(tag => tag.TextContent).ShouldBe(["Side cut unknown"]);
    }

    [Fact(DisplayName = "A match should be marked")]
    public void Render_ShouldMarkAMatch()
    {
        // Arrange
        var registration = RegistrationViewModelFactory.Create();

        // Act
        var cut = Render(registration, isMatch: true);

        // Assert
        cut.Find("li").ClassList.ShouldContain("match");
        cut.Find("mark").TextContent.ShouldBe(RegistrationViewModelFactory.ValidBowlerName);
    }

    [Fact(DisplayName = "A bowler with no lane should have no letter")]
    public void Render_ShouldShowNoLetter_WhenThereIsNoLane()
    {
        // Arrange
        var registration = RegistrationViewModelFactory.Create(hasLane: false);

        // Act
        var cut = Render(registration);

        // Assert
        cut.FindAll("b").ShouldBeEmpty();
        cut.Find("li").ClassList.ShouldContain("no-spot");
    }
}