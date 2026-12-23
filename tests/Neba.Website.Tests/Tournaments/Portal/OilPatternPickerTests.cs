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
        bool canAdd = true,
        Func<CreateOilPatternRequest, CancellationToken, Task<ErrorOr<CreatedOilPatternResponse>>>? onCreate = null)
        => _ctx.Render<OilPatternPicker>(p =>
        {
            p.Add(x => x.Patterns, patterns ?? []);
            p.Add(x => x.CanAdd, canAdd);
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
        cut.Find(".pattern dl").TextContent.ShouldContain("Distance");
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
    [InlineData("new-pattern-length", "Distance is required.", TestDisplayName = "Blank length")]
    [InlineData("new-pattern-volume", "Volume is required.", TestDisplayName = "Blank volume")]
    [InlineData("new-pattern-left", "Left ratio is required.", TestDisplayName = "Blank left ratio")]
    [InlineData("new-pattern-right", "Right ratio is required.", TestDisplayName = "Blank right ratio")]
    public void Click_ShouldShowValidationErrorAndNotCallHandler_WhenRequiredFieldIsBlank(string blankFieldId, string expectedError)
    {
        // Arrange — the default Render() stub throws if OnCreatePatternRequestedAsync is ever invoked,
        // so reaching the assertions below without an exception proves the handler was never called.
        var cut = Render();
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Add new").Click();
        FillNewPatternForm(cut, exceptFieldId: blankFieldId);

        // Act
        cut.Find("form").Submit();

        // Assert
        ShownErrors(cut).ShouldBe([expectedError]);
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
        cut.Find("form").Submit();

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
        cut.Find("form").Submit();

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

    private static IEnumerable<string> ShownErrors(IRenderedComponent<OilPatternPicker> cut)
        => cut.FindAll(".validation-message").Select(message => message.TextContent).Where(text => text.Length > 0);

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
        cut.Find("form").Submit();

        // Assert
        ShownErrors(cut).ShouldBe(["Enter the Kegel ID or the pattern's Kegel link, or leave it blank."]);
    }

    [Fact(DisplayName = "Without CanAdd there should be no Add new")]
    public void Render_ShouldOfferNoAddNew_WithoutCanAdd()
    {
        // Arrange
        // Act
        var cut = Render(canAdd: false);

        // Assert
        cut.FindAll(".neba-segment-button").ShouldBeEmpty();
        cut.FindAll("#pattern-search").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Warnings should show under the added pattern and clear on a new choice")]
    public async Task Submit_ShouldShowWarnings_UntilAnotherPatternIsChosen()
    {
        // Arrange
        var other = OilPatternSummaryResponseFactory.Create(name: "Typhoon");
        var created = CreatedOilPatternResponseFactory.Create(
            name: "Bermuda Wedge", warnings: [OilPatternKegelWarningResponseFactory.Create()]);
        var cut = Render([other], onCreate: (_, _) => Task.FromResult<ErrorOr<CreatedOilPatternResponse>>(created));
        Press(cut, "Add new");
        FillNewPatternForm(cut);
        await cut.Find("form").SubmitAsync();
        cut.Find(".mgmt-note-warn").TextContent.ShouldContain(OilPatternKegelWarningResponseFactory.ValidKegelName);

        // Act
        await cut.Find("#pattern-search").FocusAsync();
        await cut.FindAll("[role=option]").First(option => option.TextContent.Contains("Typhoon", StringComparison.Ordinal)).ClickAsync();

        // Assert
        cut.FindAll(".mgmt-note-warn").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should add once when the form is submitted twice")]
    public async Task Submit_ShouldAddOnce_WhenSubmittedTwice()
    {
        // Arrange
        var answer = new TaskCompletionSource<ErrorOr<CreatedOilPatternResponse>>();
        var calls = 0;
        var cut = Render(onCreate: (_, _) =>
        {
            calls++;
#pragma warning disable VSTHRD003 // The test completes this task itself.
            return answer.Task;
#pragma warning restore VSTHRD003
        });
        Press(cut, "Add new");
        FillNewPatternForm(cut);
        var form = cut.Find("form");

        // Act
        var first = form.SubmitAsync();
        var second = form.SubmitAsync();
        answer.SetResult(CreatedOilPatternResponseFactory.Create());
        await Task.WhenAll(first, second);

        // Assert
        calls.ShouldBe(1);
    }

    [Fact(DisplayName = "Should say the pattern may have been added when the outcome is unknown")]
    public void Click_ShouldSayOutcomeIsUnknown_WhenCreateFails()
    {
        // Arrange
        var cut = Render(onCreate: (_, _) => Task.FromResult<ErrorOr<CreatedOilPatternResponse>>(
            Error.Failure(description: "socket closed")));
        Press(cut, "Add new");
        FillNewPatternForm(cut);

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("p.text-red-600").TextContent.ShouldContain("may or may not have been added");
    }
}