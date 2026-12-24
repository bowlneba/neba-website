using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class LanePairBoxTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<LanePairBox> Render(LanePairViewModel pair, params string[] search)
        => _ctx.Render<LanePairBox>(parameters => parameters
            .Add(box => box.Pair, pair)
            .Add(box => box.SearchWords, search)
            .Add(box => box.MovedIds, new HashSet<string>()));

    private static string?[] Pins(IRenderedComponent<LanePairBox> cut)
        => [.. cut.FindAll(".pins i").Select(pin => pin.GetAttribute("class"))];

    [Fact(DisplayName = "A pair should show how full it is, with a pin for each place")]
    public void Render_ShouldShowPaidReservedAndOpenPlaces()
    {
        // Arrange
        var pair = LanePairViewModelFactory.Create(bowlers:
        [
            RegistrationViewModelFactory.Create(registrationId: "a"),
            RegistrationViewModelFactory.Create(registrationId: "b", isPaid: false, spotLetter: "B")
        ]);

        // Act
        var cut = Render(pair);

        // Assert
        cut.Find(".count").TextContent.ShouldBe("2 of 5");
        cut.Find("h2").TextContent.ShouldBe("Lanes 11-12");
        Pins(cut).ShouldBe(["paid", "reserved", null, null, null]);
    }

    [Fact(DisplayName = "With no most known, only the bowlers should have pins")]
    public void Render_ShouldPinOnlyBowlers_WhenTheMostIsNotKnown()
    {
        // Arrange
        var pair = LanePairViewModelFactory.Create(hasMax: false, bowlers: RegistrationViewModelFactory.Bogus(3, 3811));

        // Act
        var cut = Render(pair);

        // Assert
        cut.Find(".count").TextContent.ShouldBe("3 bowlers");
        Pins(cut).Length.ShouldBe(3);
    }

    [Fact(DisplayName = "A pair over the limit should say so and mark the extra bowler")]
    public void Render_ShouldMarkOverTheLimit()
    {
        // Arrange
        var pair = LanePairViewModelFactory.Create(maxBowlers: 2, bowlers: RegistrationViewModelFactory.Bogus(3, 3812));

        // Act
        var cut = Render(pair);

        // Assert
        cut.Find("li.pair").ClassList.ShouldContain("over");
        cut.Find(".count").TextContent.ShouldBe("3 of 2, over the limit");
        Pins(cut).ShouldBe(["paid", "paid", "extra"]);
    }

    [Fact(DisplayName = "An empty pair should say only that it is empty")]
    public void Render_ShouldSayEmpty_WhenNobodyIsOnIt()
    {
        // Arrange
        var pair = LanePairViewModelFactory.Create(bowlers: []);

        // Act
        var cut = Render(pair);

        // Assert
        cut.Find("p").TextContent.ShouldBe("Empty");
        cut.FindAll("li.row").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler should show their letter and no lane number")]
    public void Render_ShouldShowTheLetterOnly()
    {
        // Arrange
        var pair = LanePairViewModelFactory.Create();

        // Act
        var cut = Render(pair);

        // Assert
        cut.Find("li.row b").TextContent.ShouldBe("A");
        cut.Find("li.row").TextContent.ShouldNotContain("11");
    }
}
