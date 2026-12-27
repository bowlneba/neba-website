using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.Website.Server.Management.BowlingCenters;

using static Neba.Website.Tests.Management.AddressPageActions;

namespace Neba.Website.Tests.Management.BowlingCenters;

[UnitTest]
[Component("Website.Management.BowlingCenters")]
public sealed class CenterLaneEditorTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly List<SaveBowlingCenterLanesInput> _saved = [];
    private readonly List<bool> _dirty = [];

    public CenterLaneEditorTests() => _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Each stored range should be a row with its pin fall chosen")]
    public void Editor_ShouldShowStoredRanges()
    {
        // Arrange & Act
        var cut = Render(
            BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 22),
            BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 27, endLane: 60, pinFallType: PinFallType.StringPin));

        // Assert
        cut.FindAll(".lane-row").Count.ShouldBe(2);
        cut.Find("#lane-start-1").GetAttribute("value").ShouldBe("27");
        cut.Find("#lane-end-1").GetAttribute("value").ShouldBe("60");
        cut.Find("#lane-pin-0").GetAttribute("value").ShouldBe("FF");
        cut.Find("#lane-pin-1").GetAttribute("value").ShouldBe("SP");
    }

    [Fact(DisplayName = "A center with no lanes should start with one blank row that cannot be removed")]
    public void Editor_ShouldStartBlank_WhenNoLanes()
    {
        // Arrange & Act
        var cut = Render();

        // Assert
        cut.FindAll(".lane-row").ShouldHaveSingleItem();
        cut.Find("#lane-start-0").GetAttribute("value").ShouldBeNullOrEmpty();
        cut.Find(".lane-remove").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Add and Remove should change the rows")]
    public async Task Editor_ShouldAddAndRemoveRows()
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create());

        // Act
        await ClickAsync(cut, "Add range");
        var added = cut.FindAll(".lane-row").Count;
        await cut.FindAll(".lane-remove")[1].ClickAsync(new());

        // Assert
        _ctx.JSInterop.VerifyFocusAsyncInvoke(3);
        added.ShouldBe(2);
        cut.FindAll(".lane-row").ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Add range should stop at 50 rows")]
    public void Editor_ShouldDisableAdd_AtMostRanges()
    {
        // Arrange
        var ranges = Enumerable.Range(0, 50)
            .Select(i => BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: (i * 4) + 1, endLane: (i * 4) + 2));

        // Act
        var cut = Render([.. ranges]);

        // Assert
        Button(cut, "Add range").HasAttribute("disabled").ShouldBeTrue();
    }

    [Theory(DisplayName = "The old and new totals should follow the rows")]
    [InlineData("27", "60", "→ 56 lanes (28 pairs)", TestDisplayName = "A gap")]
    [InlineData("21", "60", "→ 60 lanes (30 pairs)", TestDisplayName = "An overlap")]
    [InlineData("27", "", "→ 22 lanes (11 pairs)", TestDisplayName = "A blank number")]
    public async Task Editor_ShouldTotalRows(string start, string end, string expected)
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 22));
        await ClickAsync(cut, "Add range");

        // Act
        await TypeAsync(cut, "#lane-start-1", start);
        await TypeAsync(cut, "#lane-end-1", end);

        // Assert
        cut.Find(".lane-was").TextContent.ShouldBe("22 lanes (11 pairs)");
        cut.Find(".lane-now").TextContent.ShouldBe(expected);
    }

    [Theory(DisplayName = "A blank or out of range number should be refused, naming the row")]
    [InlineData("", "Range 1: enter both lane numbers.", TestDisplayName = "Blank")]
    [InlineData("201", "Range 1: lane numbers must be from 1 to 200.", TestDisplayName = "Past 200")]
    public async Task Save_ShouldRefuseRow(string end, string message)
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create());
        await TypeAsync(cut, "#lane-end-0", end);

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Find(".lane-error").TextContent.ShouldBe(message);
        cut.Find("#lane-end-0").GetAttribute("aria-invalid").ShouldBe("true");
        cut.Find("#lane-end-0").GetAttribute("aria-describedby").ShouldBe(cut.Find(".lane-error").Id);
        _saved.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A refused save should focus the number at fault")]
    [InlineData("", "22", true, TestDisplayName = "Blank first lane")]
    [InlineData("1", "", false, TestDisplayName = "Blank last lane")]
    [InlineData("1", "201", false, TestDisplayName = "Last lane past 200")]
    public async Task Save_ShouldFocusFailedNumber(string start, string end, bool isFirstLane)
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create());
        await TypeAsync(cut, "#lane-start-0", start);
        await TypeAsync(cut, "#lane-end-0", end);

        // Act
        await SubmitAsync(cut);

        // Assert
        // The form opens with focus on First lane, so the second call shows whether Save went back there.
        var focused = _ctx.JSInterop.VerifyFocusAsyncInvoke(2)
            .Select(call => call.Arguments[0].ShouldBeOfType<ElementReference>().Id)
            .ToList();
        (focused[1] == focused[0]).ShouldBe(isFirstLane);
    }

    [Theory(DisplayName = "A row's message should clear when the row is edited or a row is removed")]
    [InlineData(false, TestDisplayName = "Edited")]
    [InlineData(true, TestDisplayName = "Removed")]
    public async Task Editor_ShouldClearRowError(bool remove)
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create());
        await ClickAsync(cut, "Add range");
        await SubmitAsync(cut);
        var shown = cut.FindAll(".lane-error").Count;

        // Act
        if (remove)
        {
            await cut.Find("[aria-label='Remove range 1']").ClickAsync(new());
        }
        else
        {
            await TypeAsync(cut, "#lane-start-1", "27");
        }

        // Assert
        shown.ShouldBe(1);
        cut.FindAll(".lane-error").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A pin fall type the form does not know should be sent unchosen, not as Free Fall")]
    public async Task Save_ShouldNotGuessPinFall()
    {
        // Arrange
        var range = BowlingCenterRecordLaneRangeResponseFactory.Create() with { PinFallType = "Magnetic" };
        var cut = Render(range);

        // Act
        await SubmitAsync(cut);

        // Assert
        _saved.ShouldHaveSingleItem().Ranges.ShouldHaveSingleItem().PinFallType.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The form's own refusal should hide an earlier server message until the next one")]
    public async Task Save_ShouldHideOldNotice()
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create());
        cut.Render(p => p.Add(x => x.Notice, new LaneNotice(null, ["Old message."])));
        await TypeAsync(cut, "#lane-end-0", "");

        // Act
        await SubmitAsync(cut);
        var hidden = cut.FindAll(".lane-notice").Count;
        cut.Render(p => p.Add(x => x.Notice, new LaneNotice(null, ["New message."])));

        // Assert
        hidden.ShouldBe(0);
        cut.Find(".lane-notice").TextContent.ShouldContain("New message.");
    }

    [Fact(DisplayName = "A server message should take focus")]
    public void Editor_ShouldFocusNotice()
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create());

        // Act
        cut.Render(p => p.Add(x => x.Notice, new LaneNotice(null, ["Refused."])));

        // Assert
        _ctx.JSInterop.VerifyFocusAsyncInvoke(2);
    }

    [Fact(DisplayName = "A stored range that breaks a rule should load and be sent as it is")]
    public async Task Save_ShouldSendStoredRange_WhenItBreaksARule()
    {
        // Arrange
        var range = BowlingCenterRecordLaneRangeResponseFactory.Create() with { StartLane = 1, EndLane = 3 };
        var cut = Render(range);

        // Act
        await SubmitAsync(cut);

        // Assert
        _saved.ShouldHaveSingleItem().Ranges.ShouldHaveSingleItem().EndLane.ShouldBe(3);
    }

    [Fact(DisplayName = "Save should send the version and the pin fall values")]
    public async Task Save_ShouldSendVersionAndValues()
    {
        // Arrange
        var cut = Render(
            BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 22),
            BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 27, endLane: 60, pinFallType: PinFallType.StringPin));

        // Act
        await SubmitAsync(cut);

        // Assert
        var input = _saved.ShouldHaveSingleItem();
        input.Version.ShouldBe(BowlingCenterRecordResponseFactory.ValidVersion);
        input.Ranges.Select(range => (range.StartLane, range.EndLane, range.PinFallType))
            .ShouldBe([(1, 22, "FF"), (27, 60, "SP")]);
    }

    [Fact(DisplayName = "The form should be dirty after a change and clean once changed back")]
    public async Task Editor_ShouldReportDirty()
    {
        // Arrange
        var cut = Render(BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 10));

        // Act
        await TypeAsync(cut, "#lane-end-0", "12");
        await TypeAsync(cut, "#lane-end-0", "10");

        // Assert
        _dirty.ShouldBe([true, false]);
    }

    private static Task TypeAsync(IRenderedComponent<CenterLaneEditor> cut, string selector, string value)
        => cut.Find(selector).InputAsync(new ChangeEventArgs { Value = value });

    private static Task SubmitAsync(IRenderedComponent<CenterLaneEditor> cut) => cut.Find("form").SubmitAsync();

    private IRenderedComponent<CenterLaneEditor> Render(params BowlingCenterRecordLaneRangeResponse[] ranges)
        => _ctx.Render<CenterLaneEditor>(p => p
            .Add(x => x.Center, BowlingCenterRecordResponseFactory.Create(laneRanges: ranges))
            .Add(x => x.OnSave, _saved.Add)
            .Add(x => x.OnCancel, () => { })
            .Add(x => x.OnReload, () => { })
            .Add(x => x.OnDirtyChanged, _dirty.Add));
}