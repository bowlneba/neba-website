using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.SquadPicker")]
public sealed class SquadPickerTests : IDisposable
{
    private static readonly PortalSquad First = PortalSquadFactory.Create(id: "a", number: 1);
    private static readonly PortalSquad Second = PortalSquadFactory.Create(
        id: "b", number: 2, startsAt: new DateTime(2027, 1, 16, 14, 30, 0, DateTimeKind.Unspecified));

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<SquadPicker> Render(IReadOnlyList<PortalSquad> squads, string? currentId = null)
        => _ctx.Render<SquadPicker>(parameters => parameters
            .Add(picker => picker.Squads, squads)
            .Add(picker => picker.CurrentId, currentId)
            .Add(picker => picker.HrefFor, squadId => $"/squads/{squadId}/lanes"));

    [Fact(DisplayName = "Should link to every squad and mark the current one")]
    public void Render_ShouldLinkToSquads_WhenThereAreSeveral()
    {
        // Arrange
        // Act
        var cut = Render([First, Second], "b");

        // Assert
        var links = cut.FindAll(".squad-row a");
        links.Select(link => link.GetAttribute("href")).ShouldBe(["/squads/a/lanes", "/squads/b/lanes"]);
        links.Select(link => link.GetAttribute("aria-current")).ShouldBe([null, "page"]);
        links[1].QuerySelector(".squad-name")!.TextContent.ShouldBe("Squad 2");
        links[1].QuerySelector(".squad-when")!.TextContent.ShouldBe("Saturday, 2:30 PM");
    }

    [Fact(DisplayName = "The dropdown should offer the same squads and open the chosen one")]
    public void Choose_ShouldOpenSquad_WhenPickedInDropdown()
    {
        // Arrange
        var cut = Render([First, Second], "a");

        // Act
        cut.Find("select").Change("b");

        // Assert
        cut.FindAll("option").Select(option => option.TextContent)
            .ShouldBe(["Squad 1, Saturday, 10:00 AM", "Squad 2, Saturday, 2:30 PM"]);
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/squads/b/lanes");
    }

    [Fact(DisplayName = "One squad should show its day and time, with nothing to choose and no number")]
    public void Render_ShouldShowPlainText_WhenThereIsOneSquad()
    {
        // Arrange
        // Act
        var cut = Render([First], "a");

        // Assert
        cut.MarkupMatches("""<p class="squad-only">Saturday, 10:00 AM</p>""");
    }

    [Fact(DisplayName = "No squads should show nothing")]
    public void Render_ShouldShowNothing_WhenThereAreNoSquads()
    {
        // Arrange
        // Act
        var cut = Render([]);

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
    }

    [Theory(DisplayName = "The dropdown should ask for a squad only when none is current")]
    [InlineData(null, true, TestDisplayName = "None current")]
    [InlineData("a", false, TestDisplayName = "One current")]
    public void Render_ShouldOfferToChoose_WhenNoSquadIsCurrent(string? currentId, bool expected)
    {
        // Arrange

        // Act
        var cut = Render([First, Second], currentId);

        // Assert
        cut.FindAll("option").Any(option => option.TextContent == "Choose a squad").ShouldBe(expected);
    }
}
