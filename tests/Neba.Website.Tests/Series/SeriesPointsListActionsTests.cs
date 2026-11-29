using System.Net;

using Bunit;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreatePointsListOverride;
using Neba.Api.Contracts.Series.CreateStageOverride;
using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.Api.Contracts.Series.MakePointsListOfficial;
using Neba.Api.Contracts.Series.RecomputePointsList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesPointsListActionsTests : IDisposable
{
    private readonly SeriesDetailHost _host = new();

    public void Dispose() => _host.Dispose();

    private IRenderedComponent<SeriesDetail> RenderList(PointsListResponse list)
    {
        var advancement = SeriesAdvancementResponseFactory.Create(
            version: 4,
            stages: [StageAdvancementResponseFactory.Create(stageId: "q1", status: "Official")],
            pointsList: list);
        _host.SignInAsAdmin();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancement(advancement);

        return _host.Render();
    }

    [Fact(DisplayName = "Mark official on the point list should confirm, then send the Version")]
    public async Task MakeOfficial_ShouldSendTheVersion()
    {
        // Arrange
        var requests = new List<MakePointsListOfficialRequest>();
        _host.Api.Setup(x => x.MakePointsListOfficialAsync(SeriesDetailHost.SeriesId, It.IsAny<MakePointsListOfficialRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, MakePointsListOfficialRequest, CancellationToken>((_, request, _) => requests.Add(request))
            .ReturnsAsync(_host.NoContent());
        var cut = RenderList(PointsListResponseFactory.Create(canMakeOfficial: true));
        await cut.Find("[data-testid='points-list-make-official']").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        requests.ShouldHaveSingleItem().Official.Version.ShouldBe(4);
    }

    [Fact(DisplayName = "Add bowler on the point list should search by name and send the bowler, points and reason")]
    public async Task Add_ShouldSendBowlerPointsAndReason()
    {
        // Arrange
        var found = new CollectionResponse<BowlerSearchResponse> { Items = [new BowlerSearchResponse { BowlerId = "b9", Name = "Nia New" }] };
        using var search = new StubApiResponse<CollectionResponse<BowlerSearchResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = found,
        };
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Nia", It.IsAny<CancellationToken>())).ReturnsAsync(search);
        var requests = new List<CreatePointsListOverrideRequest>();
        _host.Api.Setup(x => x.CreatePointsListOverrideAsync(SeriesDetailHost.SeriesId, It.IsAny<CreatePointsListOverrideRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, CreatePointsListOverrideRequest, CancellationToken>((_, request, _) => requests.Add(request))
            .ReturnsAsync(_host.CreatedPointsListOverride());
        var cut = RenderList(PointsListResponseFactory.Create(entries: []));
        await cut.Find("[data-testid='series-points-list-card'] .series-expander").ClickAsync();
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();

        // Act
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").InputAsync("Nia");
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-autocomplete-option").ShouldHaveSingleItem());
        await cut.InvokeAsync(() => cut.Find(".neba-autocomplete-option").Click());
        await cut.Find("#override-points").ChangeAsync("375");
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-reason']").Input("Printed list."));
        await cut.Find("[data-testid='stage-override-save']").ClickAsync();

        // Assert
        var sent = requests.ShouldHaveSingleItem().PointsListOverride;
        sent.BowlerId.ShouldBe("b9");
        sent.Points.ShouldBe(375);
        sent.Reason.ShouldBe("Printed list.");
        sent.Version.ShouldBe(4);
    }

    private static PointsListResponse WithEntryAndPick()
        => PointsListResponseFactory.Create(
            entries: [PointsListEntryResponseFactory.Create(bowlerId: "b1")],
            overrides: [PointsListOverrideResponseFactory.Create(overrideId: "ov-1", bowlerId: "b2")]);

    private static Task ExpandAsync(IRenderedComponent<SeriesDetail> cut)
        => cut.Find("[data-testid='series-points-list-card'] .series-expander").ClickAsync();

    [Theory(DisplayName = "Recompute on the point list should run at once, or ask first when the list is Official")]
    [InlineData("Computed", false, TestDisplayName = "Computed runs at once")]
    [InlineData("Official", true, TestDisplayName = "Official asks first")]
    public async Task Recompute_ShouldConfirmOnlyWhenOfficial(string status, bool confirm)
    {
        // Arrange
        var requests = new List<RecomputePointsListRequest>();
        _host.Api.Setup(x => x.RecomputePointsListAsync(SeriesDetailHost.SeriesId, It.IsAny<RecomputePointsListRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, RecomputePointsListRequest, CancellationToken>((_, request, _) => requests.Add(request))
            .ReturnsAsync(_host.NoContent());
        var cut = RenderList(PointsListResponseFactory.Create(status: status));
        await cut.Find("[data-testid='points-list-recompute']").ClickAsync();

        // Act
        if (confirm)
        {
            requests.ShouldBeEmpty();
            await cut.Find(".confirm-action-modal-confirm").ClickAsync();
        }

        // Assert
        requests.ShouldHaveSingleItem().Recomputation.ConfirmResetOfficial.ShouldBe(confirm);
    }

    [Fact(DisplayName = "Clear on the point list should send the bowler as a Clear with the reason")]
    public async Task Clear_ShouldSendTheBowler()
    {
        // Arrange
        var requests = new List<CreatePointsListOverrideRequest>();
        _host.Api.Setup(x => x.CreatePointsListOverrideAsync(SeriesDetailHost.SeriesId, It.IsAny<CreatePointsListOverrideRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, CreatePointsListOverrideRequest, CancellationToken>((_, request, _) => requests.Add(request))
            .ReturnsAsync(_host.CreatedPointsListOverride());
        var cut = RenderList(WithEntryAndPick());
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-clear'][data-bowler-id='b1']").ClickAsync();
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-reason']").Input("Withdrew."));

        // Act
        await cut.Find("[data-testid='stage-override-save']").ClickAsync();

        // Assert
        var sent = requests.ShouldHaveSingleItem().PointsListOverride;
        sent.Kind.ShouldBe(OverrideKindValues.Clear);
        sent.BowlerId.ShouldBe("b1");
        sent.Points.ShouldBeNull();
    }

    [Fact(DisplayName = "Removing a point list pick should confirm, then send the override id and Version")]
    public async Task RemoveOverride_ShouldSendIdAndVersion()
    {
        // Arrange
        var sent = new List<(string Id, int Version)>();
        _host.Api.Setup(x => x.RemovePointsListOverrideAsync(SeriesDetailHost.SeriesId, It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, int, CancellationToken>((_, id, version, _) => sent.Add((id, version)))
            .ReturnsAsync(_host.NoContent());
        var cut = RenderList(WithEntryAndPick());
        await ExpandAsync(cut);
        await cut.Find("[data-testid='override-remove'][data-override-id='ov-1']").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        sent.ShouldBe([("ov-1", 4)]);
    }

    [Theory(DisplayName = "A refused point list write should show a toast")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "500")]
    public async Task MakeOfficial_ShouldShowAToast_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        var rejected = await _host.RejectedWriteAsync(status, "Not now.");
        _host.Api.Setup(x => x.MakePointsListOfficialAsync(SeriesDetailHost.SeriesId, It.IsAny<MakePointsListOfficialRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rejected);
        var cut = RenderList(PointsListResponseFactory.Create(canMakeOfficial: true));
        await cut.Find("[data-testid='points-list-make-official']").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        _host.Toasts.Current.ShouldNotBeNull();
        cut.FindAll(".confirm-action-modal-confirm").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Typing a new search after picking a bowler should drop the pick, so Save is off")]
    public async Task Add_ShouldDropThePick_WhenTheSearchChanges()
    {
        // Arrange
        using var search = new StubApiResponse<CollectionResponse<BowlerSearchResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = new CollectionResponse<BowlerSearchResponse> { Items = [new BowlerSearchResponse { BowlerId = "b9", Name = "Nia New" }] },
        };
        _host.Bowlers.Setup(x => x.SearchBowlersAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(search);
        var cut = RenderList(PointsListResponseFactory.Create(entries: []));
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").InputAsync("Nia");
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-autocomplete-option").ShouldHaveSingleItem());
        await cut.InvokeAsync(() => cut.Find(".neba-autocomplete-option").Click());
        await cut.Find("#override-points").ChangeAsync("375");
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-reason']").Input("Printed list."));
        cut.Find("[data-testid='stage-override-save']").HasAttribute("disabled").ShouldBeFalse();

        // Act
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-bowler'] input").Input("Zed"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("[data-testid='stage-override-save']").HasAttribute("disabled").ShouldBeTrue());
    }

    [Fact(DisplayName = "The picker should say it is searching until the result arrives, and the points field should be marked required")]
    public async Task Add_ShouldShowSearchingAndRequiredPoints()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<CollectionResponse<BowlerSearchResponse>>>();
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Nia", It.IsAny<CancellationToken>())).Returns(pending.Task);
        var cut = RenderList(PointsListResponseFactory.Create(entries: []));
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();

        // Act
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-bowler'] input").Input("Nia"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-empty").TextContent.ShouldContain("Searching..."));
        cut.Find("label[for='override-points']").TextContent.ShouldContain("(required)");
    }

    [Fact(DisplayName = "A refused recompute should show a toast")]
    public async Task Recompute_ShouldShowAToast_WhenRefused()
    {
        // Arrange
        var rejected = await _host.RejectedWriteAsync(HttpStatusCode.UnprocessableEntity, "Not now.");
        _host.Api.Setup(x => x.RecomputePointsListAsync(SeriesDetailHost.SeriesId, It.IsAny<RecomputePointsListRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rejected);
        var cut = RenderList(PointsListResponseFactory.Create(status: "Computed"));

        // Act
        await cut.Find("[data-testid='points-list-recompute']").ClickAsync();

        // Assert
        _host.Toasts.Current!.Title.ShouldBe("Recompute Failed");
    }

    [Fact(DisplayName = "A recompute that conflicts on an Official list should ask again")]
    public async Task Recompute_ShouldAskAgain_OnConflict()
    {
        // Arrange
        var rejected = await _host.RejectedWriteAsync(HttpStatusCode.Conflict, "The list became official.");
        _host.Api.Setup(x => x.RecomputePointsListAsync(SeriesDetailHost.SeriesId, It.IsAny<RecomputePointsListRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rejected);
        var cut = RenderList(PointsListResponseFactory.Create(status: "Official"));
        await cut.Find("[data-testid='points-list-recompute']").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        cut.FindAll(".confirm-action-modal-confirm").ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "A failed Clear should stay in the pop-up for a 422, and close with a toast otherwise")]
    [InlineData(HttpStatusCode.UnprocessableEntity, true, TestDisplayName = "422")]
    [InlineData(HttpStatusCode.InternalServerError, false, TestDisplayName = "500")]
    public async Task Clear_ShouldHandleFailure(HttpStatusCode status, bool staysOpen)
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/series");
        using var body = new HttpResponseMessage(status)
        {
            Content = new StringContent("{\"status\":" + (int)status + ",\"title\":\"Error\",\"errors\":[{\"name\":\"generalErrors\",\"reason\":\"Not now.\"}]}"),
        };
        using var failed = new StubApiResponse<CreatedPointsListOverrideResponse>
        {
            IsSuccessStatusCode = false,
            StatusCode = status,
            Error = await ApiException.Create(request, HttpMethod.Post, body, new RefitSettings()),
        };
        _host.Api.Setup(x => x.CreatePointsListOverrideAsync(SeriesDetailHost.SeriesId, It.IsAny<CreatePointsListOverrideRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(failed);
        var cut = RenderList(WithEntryAndPick());
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-clear'][data-bowler-id='b1']").ClickAsync();
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-reason']").Input("Withdrew."));

        // Act
        await cut.Find("[data-testid='stage-override-save']").ClickAsync();

        // Assert
        (cut.FindAll("[data-testid='stage-override-save']").Count == 1).ShouldBe(staysOpen);
        (_host.Toasts.Current is null).ShouldBe(staysOpen);
    }

    [Fact(DisplayName = "A refused removal of a point list pick should show a toast")]
    public async Task RemoveOverride_ShouldShowAToast_WhenRefused()
    {
        // Arrange
        _host.Api.Setup(x => x.RemovePointsListOverrideAsync(SeriesDetailHost.SeriesId, "ov-1", 4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = RenderList(WithEntryAndPick());
        await ExpandAsync(cut);
        await cut.Find("[data-testid='override-remove'][data-override-id='ov-1']").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        _host.Toasts.Current!.Title.ShouldBe("Remove Failed");
    }

    [Fact(DisplayName = "Cancel should close the point list Mark official confirmation without a call")]
    public async Task MakeOfficial_ShouldSendNothing_WhenCancelled()
    {
        // Arrange
        var cut = RenderList(PointsListResponseFactory.Create(canMakeOfficial: true));
        await cut.Find("[data-testid='points-list-make-official']").ClickAsync();

        // Act
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Assert
        cut.FindAll(".confirm-action-modal-confirm").ShouldBeEmpty();
        _host.Api.Verify(
            x => x.MakePointsListOfficialAsync(It.IsAny<string>(), It.IsAny<MakePointsListOfficialRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "The picker should ask for three letters, and say when the search fails")]
    public async Task Add_ShouldExplainShortAndFailedSearches()
    {
        // Arrange
        using var failed = new StubApiResponse<CollectionResponse<BowlerSearchResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = HttpStatusCode.InternalServerError,
        };
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Nia", It.IsAny<CancellationToken>())).ReturnsAsync(failed);
        var cut = RenderList(PointsListResponseFactory.Create(entries: []));
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-bowler'] input").Input("Ni"));
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-empty").TextContent.ShouldContain("at least 3 letters"));

        // Act
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-bowler'] input").Input("Nia"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-empty").TextContent.ShouldContain("Search is unavailable"));
    }

    [Fact(DisplayName = "A search still running when the pop-up closes should not fill the next one")]
    public async Task Add_ShouldDropALateSearch_AfterReopening()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<CollectionResponse<BowlerSearchResponse>>>();
        using var late = new StubApiResponse<CollectionResponse<BowlerSearchResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = new CollectionResponse<BowlerSearchResponse> { Items = [new BowlerSearchResponse { BowlerId = "b9", Name = "Nia New" }] },
        };
        var searched = new TaskCompletionSource();
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Nia", It.IsAny<CancellationToken>()))
            .Callback(() => searched.TrySetResult())
            .Returns(pending.Task);
        var cut = RenderList(PointsListResponseFactory.Create(entries: []));
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-bowler'] input").Input("Nia"));
        await searched.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();

        // Act
        await cut.InvokeAsync(() => pending.SetResult(late));
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();

        // Assert
        cut.FindAll(".neba-autocomplete-option").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Changing the search text should drop the earlier matches at once")]
    public async Task Add_ShouldDropEarlierMatches_WhenTheSearchTextChanges()
    {
        // Arrange
        using var search = new StubApiResponse<CollectionResponse<BowlerSearchResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = new CollectionResponse<BowlerSearchResponse> { Items = [new BowlerSearchResponse { BowlerId = "b9", Name = "Nia New" }] },
        };
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Nia", It.IsAny<CancellationToken>())).ReturnsAsync(search);
        var cut = RenderList(PointsListResponseFactory.Create(entries: []));
        await ExpandAsync(cut);
        await cut.Find("[data-testid='points-list-add-bowler']").ClickAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").FocusAsync();
        await cut.Find("[data-testid='stage-override-bowler'] input").InputAsync("Nia");
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-autocomplete-option").ShouldHaveSingleItem());

        // Act: too short to search, so nothing replaces the old matches
        await cut.InvokeAsync(() => cut.Find("[data-testid='stage-override-bowler'] input").Input("Ze"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-autocomplete-option").ShouldBeEmpty());
    }
}
