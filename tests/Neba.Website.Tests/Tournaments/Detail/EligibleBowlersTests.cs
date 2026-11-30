using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Detail.EligibleBowlers")]
public sealed class EligibleBowlersTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public EligibleBowlersTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should show the heading and loading state while the list is pending")]
    public void Render_ShouldShowLoading_WhenLoadIsPending()
    {
        // Arrange & Act
        var cut = _ctx.Render<EligibleBowlers>(p => p.Add(x => x.IsLoading, true));

        // Assert
        cut.Find("h2").TextContent.Trim().ShouldBe("Eligible bowlers");
        cut.Find(".eligible-bowlers__loading").ShouldNotBeNull();
        var indicator = cut.FindComponent<NebaLoadingIndicator>().Instance;
        indicator.IsVisible.ShouldBeTrue();
        indicator.Scope.ShouldBe(LoadingIndicatorScope.Section);
        cut.FindAll(".eligible-bowlers__table, .eligible-bowlers__search, .eligible-bowlers__empty, .eligible-bowlers__error").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show names and USBC IDs in the order returned")]
    public void Render_ShouldShowRows_WhenListHasBowlers()
    {
        // Arrange: not alphabetical, so a re-sort in the component would fail.
        var list = EligibleBowlersViewModelFactory.Create(bowlers:
        [
            EligibleBowlerViewModelFactory.Create(name: "Zed Young", usbcId: "2222-22222"),
            EligibleBowlerViewModelFactory.Create(name: "Ann Adams", usbcId: "1111-11111")
        ]);

        // Act
        var cut = RenderList(list);

        // Assert
        Names(cut).ShouldBe(["Zed Young", "Ann Adams"]);
        Ids(cut).ShouldBe(["2222-22222", "1111-11111"]);
        cut.FindAll(".eligible-bowlers__table th[scope=col]").Select(th => th.TextContent.Trim()).ShouldBe(["Name", "USBC ID"]);
    }

    [Fact(DisplayName = "Should show No USBC ID for a bowler without one")]
    public void Render_ShouldShowNoUsbcId_WhenBowlerHasNone()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(bowlers: [EligibleBowlerViewModelFactory.Create(usbcId: null)]);

        // Act
        var cut = RenderList(list);

        // Assert
        cut.Find(".eligible-bowlers__no-id").TextContent.Trim().ShouldBe("No USBC ID");
    }

    [Fact(DisplayName = "Should take the number in the subtitle from the response")]
    public void Render_ShouldShowThresholdInSubtitle_WhenMinimumApplies()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(minTournamentsCount: 5);

        // Act
        var cut = RenderList(list);

        // Assert
        cut.Markup.ShouldContain("Bowlers with a result in 5 or more tournaments this season.");
    }

    [Fact(DisplayName = "Should link the help button to the eligibility help doc")]
    public void Render_ShouldLinkHelp_WhenListShown()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create();

        // Act
        var cut = RenderList(list);

        // Assert
        cut.FindComponent<HelpButton>().Instance.DocName.ShouldBe("invitational-eligibility");
    }

    [Fact(DisplayName = "Should give the scroll box keyboard focus and a name, and label the search box")]
    public void Render_ShouldBeAccessible_WhenListShown()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create();

        // Act
        var cut = RenderList(list);

        // Assert
        var scroll = cut.Find(".eligible-bowlers__scroll");
        scroll.GetAttribute("tabindex").ShouldBe("0");
        scroll.GetAttribute("aria-label").ShouldNotBeNullOrWhiteSpace();
        var search = cut.Find("input.eligible-bowlers__search");
        search.GetAttribute("autocomplete").ShouldBe("off");
        cut.Find($"label[for='{search.Id}']").TextContent.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Should show the empty text with the response's number and no search box")]
    [InlineData(3, "No bowlers have reached 3 tournaments yet this season.", TestDisplayName = "Three")]
    [InlineData(5, "No bowlers have reached 5 tournaments yet this season.", TestDisplayName = "Five")]
    public void Render_ShouldShowEmptyText_WhenNobodyQualifies(int minimum, string expected)
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(minTournamentsCount: minimum, bowlers: []);

        // Act
        var cut = RenderList(list);

        // Assert
        cut.Find(".eligible-bowlers__empty").TextContent.Trim().ShouldBe(expected);
        cut.FindAll(".eligible-bowlers__search, .eligible-bowlers__table, .eligible-bowlers__count").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should render nothing when the list does not apply")]
    public void Render_ShouldRenderNothing_WhenListDoesNotApply()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.CreateNotApplicable();

        // Act
        var cut = RenderList(list);

        // Assert
        cut.Markup.ShouldBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "Should show the error text and a Try again button, keeping the heading")]
    public void Render_ShouldShowError_WhenLoadFails()
    {
        // Arrange & Act
        var cut = _ctx.Render<EligibleBowlers>(p => p.Add(x => x.LoadFailed, true));

        // Assert
        cut.Find("h2").TextContent.Trim().ShouldBe("Eligible bowlers");
        cut.Find(".eligible-bowlers__error").TextContent.ShouldContain("Could not load the eligible bowlers.");
        cut.Find("button.eligible-bowlers__retry").TextContent.Trim().ShouldBe("Try again");
        cut.FindAll(".eligible-bowlers__table, .eligible-bowlers__empty").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should raise OnRetry when Try again is clicked")]
    public void Retry_ShouldRaiseOnRetry_WhenClicked()
    {
        // Arrange
        var retries = 0;
        var cut = _ctx.Render<EligibleBowlers>(p => p
            .Add(x => x.LoadFailed, true)
            .Add(x => x.OnRetry, () => retries++));

        // Act
        cut.Find("button.eligible-bowlers__retry").Click();

        // Assert
        retries.ShouldBe(1);
    }

    [Theory(DisplayName = "Should count the bowlers with a singular or plural noun")]
    [InlineData(1, "1 bowler", TestDisplayName = "One")]
    [InlineData(24, "24 bowlers", TestDisplayName = "Many")]
    public void Render_ShouldShowCount_WhenListHasBowlers(int count, string expected)
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(bowlers: EligibleBowlerViewModelFactory.Bogus(count));

        // Act
        var cut = RenderList(list);

        // Assert
        cut.Find(".eligible-bowlers__count").TextContent.Trim().ShouldBe(expected);
    }

    [Fact(DisplayName = "Should show the filtered and total counts while filtering")]
    public void Search_ShouldShowFilteredCount_WhenFiltering()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(bowlers:
        [
            .. Enumerable.Range(0, 21).Select(_ => EligibleBowlerViewModelFactory.Create()),
            .. Enumerable.Range(0, 3).Select(_ => EligibleBowlerViewModelFactory.Create(name: "Zed Quill"))
        ]);
        var cut = RenderList(list);

        // Act
        cut.Find("input.eligible-bowlers__search").Input("quill");

        // Assert
        cut.Find(".eligible-bowlers__count").TextContent.Trim().ShouldBe("3 of 24 bowlers");
    }

    [Theory(DisplayName = "Should filter by name or USBC ID")]
    [InlineData("smith", "Dave Smith", TestDisplayName = "Part of a name")]
    [InlineData("SMITH", "Dave Smith", TestDisplayName = "Ignores case")]
    [InlineData("smith dave", "Dave Smith", TestDisplayName = "Words in any order")]
    [InlineData("  jones  ", "Mary Ann Jones", TestDisplayName = "Trims the term")]
    [InlineData("o'bri", "Pat O'Brien", TestDisplayName = "Apostrophe")]
    [InlineData("4821-09317", "Dave Smith", TestDisplayName = "ID with dash")]
    [InlineData("482109317", "Dave Smith", TestDisplayName = "ID without dash")]
    [InlineData("4821 09317", "Dave Smith", TestDisplayName = "ID with a space")]
    [InlineData("11-112", "Pat O'Brien", TestDisplayName = "Part of an ID with a misplaced dash")]
    public void Search_ShouldFilter_WhenTermMatches(string term, string expected)
    {
        // Arrange
        var cut = RenderSearchableList();

        // Act
        cut.Find("input.eligible-bowlers__search").Input(term);

        // Assert
        Names(cut).ShouldBe([expected]);
    }

    [Theory(DisplayName = "Should show the no-match message with the term")]
    [InlineData("zzz", TestDisplayName = "Unknown name")]
    [InlineData("dave jones", TestDisplayName = "Every word must match the same bowler")]
    [InlineData("-", TestDisplayName = "A term with no digit does not search IDs")]
    public void Search_ShouldShowNoMatch_WhenNothingMatches(string term)
    {
        // Arrange
        var cut = RenderSearchableList();

        // Act
        cut.Find("input.eligible-bowlers__search").Input(term);

        // Assert
        cut.Find(".eligible-bowlers__no-match").TextContent.Trim().ShouldBe($"No bowlers match “{term}”.");
        Names(cut).ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should restore the full list when the term is cleared")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    public void Search_ShouldRestoreList_WhenCleared(string cleared)
    {
        // Arrange
        var cut = RenderSearchableList();
        cut.Find("input.eligible-bowlers__search").Input("zzz");

        // Act
        cut.Find("input.eligible-bowlers__search").Input(cleared);

        // Assert
        Names(cut).ShouldBe(["Dave Smith", "Pat O'Brien", "Mary Ann Jones"]);
        cut.FindAll(".eligible-bowlers__no-match").ShouldBeEmpty();
        cut.Find(".eligible-bowlers__count").TextContent.Trim().ShouldBe("3 bowlers");
    }

    [Fact(DisplayName = "Should word the subtitle and empty text without a number when no minimum applies")]
    public void Render_ShouldOmitNumber_WhenMinimumIsNull()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(minTournamentsCount: null, bowlers: []);

        // Act
        var cut = RenderList(list);

        // Assert
        cut.Markup.ShouldContain("Bowlers who have qualified this season.");
        cut.Find(".eligible-bowlers__empty").TextContent.Trim().ShouldBe("No bowlers have qualified yet this season.");
    }

    [Fact(DisplayName = "Should match a straight apostrophe when the term has a curly one")]
    public void Search_ShouldMatch_WhenTermHasCurlyApostrophe()
    {
        // Arrange
        var cut = RenderSearchableList();

        // Act
        cut.Find("input.eligible-bowlers__search").Input("O\u2019Brien");

        // Assert
        Names(cut).ShouldBe(["Pat O'Brien"]);
    }

    [Theory(DisplayName = "Should match a straight apostrophe when the stored name has a curly one")]
    [InlineData("Pat O\u2019Brien", TestDisplayName = "Right single quote")]
    [InlineData("Pat O\u2018Brien", TestDisplayName = "Left single quote")]
    public void Search_ShouldMatch_WhenNameHasCurlyApostrophe(string name)
    {
        // Arrange
        var cut = RenderList(EligibleBowlersViewModelFactory.Create(
            bowlers: [EligibleBowlerViewModelFactory.Create(name: name)]));

        // Act
        cut.Find("input.eligible-bowlers__search").Input("o'brien");

        // Assert
        Names(cut).ShouldBe([name]);
    }

    [Fact(DisplayName = "Should filter only after typing pauses, using the last term typed")]
    public async Task Search_ShouldWaitForPause()
    {
        // Arrange
        var cut = _ctx.Render<EligibleBowlers>(p => p
            .Add(x => x.List, EligibleBowlersViewModelFactory.Create(bowlers:
            [
                EligibleBowlerViewModelFactory.Create(name: "Dave Smith"),
                EligibleBowlerViewModelFactory.Create(name: "Mary Jones")
            ]))
            .Add(x => x.DebounceMilliseconds, 100));

        // Act
        var first = cut.Find("input.eligible-bowlers__search").InputAsync("smith");
        var shownWhileTyping = Names(cut);
        var second = cut.Find("input.eligible-bowlers__search").InputAsync("jones");
        await Task.WhenAll(first, second);

        // Assert
        shownWhileTyping.ShouldBe(["Dave Smith", "Mary Jones"]);
        Names(cut).ShouldBe(["Mary Jones"]);
    }

    [Fact(DisplayName = "Should list two bowlers who share a name and have no USBC ID")]
    public void Render_ShouldListNamesakes_WhenNeitherHasUsbcId()
    {
        // Arrange
        var list = EligibleBowlersViewModelFactory.Create(bowlers:
        [
            EligibleBowlerViewModelFactory.Create(name: "Dave Smith", usbcId: null),
            EligibleBowlerViewModelFactory.Create(name: "Dave Smith", usbcId: null)
        ]);

        // Act
        var cut = RenderList(list);

        // Assert
        Names(cut).ShouldBe(["Dave Smith", "Dave Smith"]);
    }

    private IRenderedComponent<EligibleBowlers> RenderList(EligibleBowlersViewModel list)
        => _ctx.Render<EligibleBowlers>(p => p
            .Add(x => x.List, list)
            .Add(x => x.DebounceMilliseconds, 0));

    private IRenderedComponent<EligibleBowlers> RenderSearchableList()
    {
        return RenderList(EligibleBowlersViewModelFactory.Create(bowlers:
        [
            EligibleBowlerViewModelFactory.Create(name: "Dave Smith", usbcId: "4821-09317"),
            EligibleBowlerViewModelFactory.Create(name: "Pat O'Brien", usbcId: "1111-22222"),
            EligibleBowlerViewModelFactory.Create(name: "Mary Ann Jones", usbcId: null)
        ]));
    }

    private static string[] Names(IRenderedComponent<EligibleBowlers> cut)
        => [.. cut.FindAll(".eligible-bowlers__table tbody tr > :first-child").Select(cell => cell.TextContent.Trim())];

    private static string[] Ids(IRenderedComponent<EligibleBowlers> cut)
        => [.. cut.FindAll(".eligible-bowlers__table tbody tr > :nth-child(2)").Select(cell => cell.TextContent.Trim())];
}