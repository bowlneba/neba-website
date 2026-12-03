using Bunit;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Tests.Management.AddressChecking;

[UnitTest]
[Component("Website.Management.AddressChecking")]
public sealed class AddressMatchListTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly List<AddressMatchResponse> _picked = [];

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Matches should be radios in a named group, each with its confidence")]
    public void Render_ShouldListRadiosWithConfidence_WhenThereAreMatches()
    {
        // Arrange
        // Act
        var cut = Render([
            AddressMatchResponseFactory.Create(confidence: "High", matchToken: "one"),
            AddressMatchResponseFactory.Create(confidence: "Medium", matchToken: "two"),
        ]);

        // Assert
        cut.Find("fieldset legend").TextContent.ShouldBe("Possible matches");
        cut.FindAll("input[type=radio][name=match]").Count.ShouldBe(2);
        cut.FindAll(".mgmt-pill").Select(pill => pill.TextContent).ShouldBe(["High", "Medium"]);
        cut.FindAll(".mgmt-pill-good").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "A match that cannot be picked should be off, with the reason in its label")]
    [InlineData(true, "It is only part of an address.", "Partial", TestDisplayName = "Partial")]
    [InlineData(false, "It cannot be used.", "High", TestDisplayName = "Not selectable")]
    public void Render_ShouldDisableWithReason_WhenMatchCannotBePicked(bool isPartial, string reason, string pill)
    {
        // Arrange
        // Act
        var cut = Render([AddressMatchResponseFactory.Create(isPartial: isPartial, canBeSelected: false)]);

        // Assert
        cut.Find("input[type=radio]").HasAttribute("disabled").ShouldBeTrue();
        cut.Find("label").TextContent.ShouldContain(reason);
        cut.Find(".mgmt-pill").TextContent.ShouldBe(pill);
    }

    [Fact(DisplayName = "Picking a match should raise it")]
    public void Pick_ShouldRaiseMatch_WhenRadioChosen()
    {
        // Arrange
        var match = AddressMatchResponseFactory.Create();
        var cut = Render([match]);

        // Act
        cut.Find("input[type=radio]").Change(true);

        // Assert
        _picked.ShouldBe([match]);
    }

    [Fact(DisplayName = "The selected match should be checked and shown with the unit")]
    public void Render_ShouldCheckSelectedAndShowUnit_WhenTokenMatches()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<AddressMatchList>(parameters => parameters
            .Add(p => p.Legend, "Possible matches")
            .Add(p => p.Name, "match")
            .Add(p => p.Matches, [AddressMatchResponseFactory.Create(street: "12 Main St", matchToken: "one")])
            .Add(p => p.SelectedToken, "one")
            .Add(p => p.Unit, "Apt 2")
            .Add(p => p.PartialReason, "Partial.")
            .Add(p => p.NotSelectableReason, "Off.")
            .Add(p => p.OnSelected, _picked.Add));

        // Assert
        cut.Find("input[type=radio]").HasAttribute("checked").ShouldBeTrue();
        cut.Find("b").TextContent.ShouldBe("12 Main St Apt 2");
    }

    [Fact(DisplayName = "Two identical matches that cannot be picked should both show")]
    public void Render_ShouldShowBoth_WhenUnselectableMatchesAreIdentical()
    {
        // Arrange
        var match = AddressMatchResponseFactory.Create(isPartial: true);

        // Act
        var cut = Render([match, match with { }]);

        // Assert
        cut.FindAll("input[type=radio]").Count.ShouldBe(2);
    }

    [Fact(DisplayName = "With no matches the list should say so and still offer the extra choice")]
    public void Render_ShouldShowEmptyTextAndExtraChoice_WhenThereAreNoMatches()
    {
        // Arrange
        // Act
        var cut = Render([], "<label><input type=\"radio\" name=\"match\" class=\"extra\" /> Keep what I typed</label>");

        // Assert
        cut.Find("fieldset p").TextContent.ShouldBe("Nothing found.");
        cut.FindAll("fieldset input.extra").Count.ShouldBe(1);
    }

    private IRenderedComponent<AddressMatchList> Render(
        IReadOnlyCollection<AddressMatchResponse> matches, string? extraChoice = null)
        => _ctx.Render<AddressMatchList>(parameters =>
        {
            parameters
                .Add(p => p.Legend, "Possible matches")
                .Add(p => p.Name, "match")
                .Add(p => p.Matches, matches)
                .Add(p => p.PartialReason, "It is only part of an address.")
                .Add(p => p.NotSelectableReason, "It cannot be used.")
                .Add(p => p.EmptyText, "Nothing found.")
                .Add(p => p.OnSelected, _picked.Add);

            if (extraChoice is not null)
            {
                parameters.AddChildContent(extraChoice);
            }
        });
}
