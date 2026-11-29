using System.Net;

using Bunit;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.Api.Contracts.Series.CreatePointsListOverride;
using Neba.Api.Contracts.Series.CreateStageOverride;
using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.Api.Contracts.Series.MakePointsListOfficial;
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
            .ReturnsAsync(_host.Created());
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
}