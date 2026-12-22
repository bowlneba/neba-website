using Bunit;

using ErrorOr;

using Neba.Api.Contracts.OilPatterns.CreateOilPattern;
using Neba.Api.Contracts.OilPatterns.ListOilPatterns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Tournaments.Portal;

using OilPatternPicker = Neba.Website.Server.Tournaments.Portal.OilPatternPicker;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.OilPatternPicker")]
public sealed class OilPatternPickerTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public OilPatternPickerTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<OilPatternPicker> Render(
        IReadOnlyCollection<OilPatternSummaryResponse>? patterns = null,
        string? selectedId = null,
        Action<string?>? onSelected = null,
        Action? onDirty = null,
        Func<CreateOilPatternRequest, CancellationToken, Task<ErrorOr<CreatedOilPatternResponse>>>? onCreate = null)
        => _ctx.Render<OilPatternPicker>(p =>
        {
            p.Add(x => x.Patterns, patterns ?? []);
            p.Add(x => x.SelectedId, selectedId);
            p.Add(x => x.OnCreatePatternRequestedAsync,
                onCreate ??
                (Func<CreateOilPatternRequest, CancellationToken, Task<ErrorOr<CreatedOilPatternResponse>>>)((_, _) =>
                    throw new InvalidOperationException("Not expected to be called in these tests.")));

            if (onDirty is not null)
            {
                p.Add(x => x.OnDirty, onDirty);
            }

            if (onSelected is not null)
            {
                p.Add(x => x.SelectedIdChanged, onSelected);
            }
        });

    private static void Press(IRenderedComponent<OilPatternPicker> cut, string label)
        => cut.FindAll("button").First(b => b.TextContent.Trim() == label).Click();

    [Fact(DisplayName = "Should offer two modes, starting on the existing patterns")]
    public void Render_ShouldOfferTwoModes()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".neba-segment-button").Select(b => b.TextContent.Trim()).ShouldBe(["Pick existing", "Add new"]);
        cut.Find(".neba-segment-selected").TextContent.Trim().ShouldBe("Pick existing");
        cut.FindAll("#pattern-search").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should show the chosen pattern's card")]
    public void Render_ShouldShowCard_WhenPatternIsChosen()
    {
        // Arrange
        var pattern = OilPatternSummaryResponseFactory.Create(name: "Typhoon", length: 40);

        // Act
        var cut = Render([pattern], pattern.OilPatternId);

        // Assert
        cut.Find(".pattern h3").TextContent.ShouldBe("Typhoon");
        cut.Find(".pattern dl").TextContent.ShouldContain("40 ft, Medium");
    }

    [Fact(DisplayName = "Should offer the searched text as the new pattern's name when nothing matches it")]
    public void Click_ShouldCarryTypedNameOver_WhenNothingMatches()
    {
        // Arrange
        var cut = Render([OilPatternSummaryResponseFactory.Create(name: "Typhoon")]);
        cut.Find("#pattern-search").Input("Bermuda Wedge");

        // Act
        Press(cut, "Add new");

        // Assert
        cut.Find("#new-pattern-name").GetAttribute("value").ShouldBe("Bermuda Wedge");
    }

    [Theory(DisplayName = "Should show a validation error and not call the create handler when a required new-pattern field is left blank")]
    [InlineData("new-pattern-name", "Name is required.", TestDisplayName = "Blank name")]
    [InlineData("new-pattern-length", "Length is required.", TestDisplayName = "Blank length")]
    [InlineData("new-pattern-volume", "Volume is required.", TestDisplayName = "Blank volume")]
    [InlineData("new-pattern-left", "Left Ratio is required.", TestDisplayName = "Blank left ratio")]
    [InlineData("new-pattern-right", "Right Ratio is required.", TestDisplayName = "Blank right ratio")]
    public void Click_ShouldShowValidationErrorAndNotCallHandler_WhenRequiredFieldIsBlank(string blankFieldId, string expectedError)
    {
        // Arrange — the default Render() stub throws if OnCreatePatternRequestedAsync is ever invoked,
        // so reaching the assertions below without an exception proves the handler was never called.
        var cut = Render();
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Add new").Click();
        FillNewPatternForm(cut, exceptFieldId: blankFieldId);

        // Act
        cut.Find("button.neba-btn-sm").Click();

        // Assert
        cut.Find("p.text-red-600").TextContent.ShouldBe(expectedError);
    }

    [Fact(DisplayName = "Should choose the pattern just added and go back to the existing patterns")]
    public void Click_ShouldChooseNewPattern_WhenItIsAdded()
    {
        // Arrange
        var created = CreatedOilPatternResponseFactory.Create(name: "Bermuda Wedge");
        string? selected = null;
        var cut = Render(
            onSelected: id => selected = id,
            onCreate: (_, _) => Task.FromResult<ErrorOr<CreatedOilPatternResponse>>(created));
        Press(cut, "Add new");
        FillNewPatternForm(cut);

        // Act
        cut.Find("button.neba-btn-sm").Click();

        // Assert
        selected.ShouldBe(created.OilPatternId);
        cut.FindAll("#pattern-search").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "Should leave the new pattern's name blank when the search finds a pattern or is empty")]
    [InlineData("", TestDisplayName = "No search")]
    [InlineData("Typh", TestDisplayName = "Matching search")]
    public void Click_ShouldLeaveNameBlank_WhenNothingIsMissing(string search)
    {
        // Arrange
        var cut = Render([OilPatternSummaryResponseFactory.Create(name: "Typhoon")]);
        cut.Find("#pattern-search").Input(search);

        // Act
        Press(cut, "Add new");

        // Assert
        cut.Find("#new-pattern-name").GetAttribute("value").ShouldBeNullOrEmpty();
    }

    [Fact(DisplayName = "Should show why a pattern was refused and stay on Add new")]
    public void Click_ShouldShowError_WhenCreateIsRefused()
    {
        // Arrange
        var cut = Render(onCreate: (_, _) => Task.FromResult<ErrorOr<CreatedOilPatternResponse>>(
            Error.Conflict(description: "That Kegel ID is already in the library.")));
        Press(cut, "Add new");
        FillNewPatternForm(cut);

        // Act
        cut.Find("button.neba-btn-sm").Click();

        // Assert
        cut.Find("p.text-red-600").TextContent.ShouldBe("That Kegel ID is already in the library.");
        cut.Find(".neba-segment-selected").TextContent.Trim().ShouldBe("Add new");
    }

    [Fact(DisplayName = "Should tell the page when a new-pattern field is typed in")]
    public void Change_ShouldRaiseOnDirty_WhenNewPatternFieldChanges()
    {
        // Arrange
        var raised = 0;
        var cut = Render(onDirty: () => raised++);
        Press(cut, "Add new");

        // Act
        cut.Find("#new-pattern-name").Change("Bermuda Wedge");

        // Assert
        raised.ShouldBe(1);
    }

    [Theory(DisplayName = "Should link to the Kegel library only for a pattern that has a Kegel ID")]
    [InlineData(true, TestDisplayName = "Has a Kegel ID")]
    [InlineData(false, TestDisplayName = "Has none")]
    public void Render_ShouldLinkToKegel_WhenPatternHasKegelId(bool hasKegelId)
    {
        // Arrange
        var kegelId = hasKegelId ? Guid.Parse("11111111-2222-3333-4444-555555555555") : (Guid?)null;
        var pattern = OilPatternSummaryResponseFactory.Create() with { KegelId = kegelId };

        // Act
        var cut = Render([pattern], pattern.OilPatternId);

        // Assert
        cut.FindAll(".pattern a").Select(link => link.GetAttribute("href"))
            .ShouldBe(hasKegelId ? ["https://patternlibrary.kegel.net/pattern/" + kegelId] : []);
    }

    private static void FillNewPatternForm(IRenderedComponent<OilPatternPicker> cut, string? exceptFieldId = null)
    {
        if (exceptFieldId != "new-pattern-name")
        {
            cut.Find("#new-pattern-name").Change("Bermuda Wedge");
        }

        if (exceptFieldId != "new-pattern-length")
        {
            cut.Find("#new-pattern-length").Change("44");
        }

        if (exceptFieldId != "new-pattern-volume")
        {
            cut.Find("#new-pattern-volume").Change("25");
        }

        if (exceptFieldId != "new-pattern-left")
        {
            cut.Find("#new-pattern-left").Change("6");
        }

        if (exceptFieldId != "new-pattern-right")
        {
            cut.Find("#new-pattern-right").Change("4");
        }
    }

    [Fact(DisplayName = "Should refuse a Kegel ID that is not an ID, rather than drop it")]
    public void AddToLibrary_ShouldRefuse_WhenKegelIdIsNotAnId()
    {
        // Arrange
        var cut = Render();
        Press(cut, "Add new");
        cut.Find("#new-pattern-name").Change("Typhoon");
        cut.Find("#new-pattern-length").Change("40");
        cut.Find("#new-pattern-volume").Change("24");
        cut.Find("#new-pattern-left").Change("5");
        cut.Find("#new-pattern-right").Change("5");
        cut.Find("#new-pattern-kegel").Change("https://patternlibrary.kegel.net/pattern/abc");

        // Act
        Press(cut, "Add to library");

        // Assert
        cut.Markup.ShouldContain("Kegel ID must be the ID alone");
    }
}
