using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Sponsors;
using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Sponsors;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.SidePrizeFunds;

[UnitTest]
[Component("Website.Tournaments.Portal.SidePrizeFundEditPage")]
public sealed class SidePrizeFundEditPageTests : IDisposable
{
    private const string FundId = SidePrizeFundIds.ValidFundId;
    private const string ListAddress = "/tournaments/" + Id + "/portal/side-prize-funds";

    private const string Id = SidePrizeFundIds.ValidTournamentId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ISidePrizeFundsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();

    private Func<IApiResponse<SidePrizeFundsResponse>> _answer;
    private readonly Mock<ISponsorsApi> _sponsors = new(MockBehavior.Strict);

    public SidePrizeFundEditPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create());
        _api.Setup(api => api.ListAsync(Id, It.IsAny<CancellationToken>())).Returns(() => Task.FromResult(_answer()));

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(_toasts);
        _sponsors.Setup(api => api.ListActiveSponsorsAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Ok(new CollectionResponse<SponsorSummaryResponse>
            {
                Items = [SponsorSummaryResponseFactory.Create(sponsorId: SidePrizeFundIds.ValidSponsorId, name: "Acme Lanes")]
            })));
        _ctx.Services.AddSingleton(_sponsors.Object);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
        _toasts.Dispose();
    }

    private IRenderedComponent<SidePrizeFundEditPage> Render(string? fundId = null)
        => _ctx.Render<SidePrizeFundEditPage>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.FundId, fundId));

    private string Address => _ctx.Services.GetRequiredService<NavigationManager>().Uri;

    private static void FillNewFund(IRenderedComponent<SidePrizeFundEditPage> cut, string places)
    {
        cut.Find("#fund-name").Change("Youth Prize Fund");
        cut.FindAll("input[type=number]")[1].Change("17");
        cut.Find("input[aria-label='NEBA amount']").Change("100");
        cut.Find("input[aria-label='1st place pays']").Change(places);
    }

    [Fact(DisplayName = "A new fund that balances should be saved and lead back to the list")]
    public async Task Save_ShouldCreate()
    {
        // Arrange
        CreateSidePrizeFundRequest? sent = null;
        _api.Setup(api => api.CreateAsync(Id, It.IsAny<CreateSidePrizeFundRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, CreateSidePrizeFundRequest request, CancellationToken _) => sent = request)
            .Returns(() => Task.FromResult(_responses.Ok(CreatedSidePrizeFundResponseFactory.Create())));
        var cut = Render();
        FillNewFund(cut, "100");
        cut.Find(".balance").TextContent.ShouldContain("Matches the money.");

        // Act
        await cut.Find("button.save-fund").ClickAsync();

        // Assert
        var fund = sent.ShouldNotBeNull().Fund;
        fund.MaximumAge.ShouldBe(17);
        fund.NebaMoney.ShouldBe(100m);
        fund.Places.ShouldHaveSingleItem().Amount.ShouldBe(100m);
        Address.ShouldEndWith(ListAddress);
    }

    [Theory(DisplayName = "Places that do not balance should say by how much and hold back the save")]
    [InlineData("60", "$40 left to assign", TestDisplayName = "Under")]
    [InlineData("130", "$30 more than the money", TestDisplayName = "Over")]
    public async Task Save_ShouldRefuseUnbalanced(string places, string expected)
    {
        // Arrange
        var cut = Render();
        FillNewFund(cut, places);

        // Act
        await cut.Find("button.save-fund").ClickAsync();

        // Assert
        cut.Find(".balance").TextContent.ShouldContain(expected);
        cut.Markup.ShouldContain("The places must add up to the money before you can save.");
    }

    [Fact(DisplayName = "A refused save should show the API's reason and keep the form dirty")]
    public async Task Save_ShouldShowApiError()
    {
        // Arrange
        var refusal = await _responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Another fund has that name.");
        _api.Setup(api => api.EditAsync(Id, FundId, It.IsAny<EditSidePrizeFundRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(refusal));
        var cut = Render(FundId);
        await cut.Find("#fund-name").ChangeAsync(new ChangeEventArgs { Value = "Senior Fund" });

        // Act
        await cut.Find("button.save-fund").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Another fund has that name.");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "A change should mark the form dirty")]
    public void Change_ShouldGuard()
    {
        // Arrange
        var cut = Render(FundId);
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();

        // Act
        cut.Find("#fund-name").Change("Other");

        // Assert
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "A sponsor no longer active should stay on its line")]
    public void Render_ShouldKeepInactiveSponsor()
    {
        // Arrange
        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create(funds:
        [
            SidePrizeFundResponseFactory.Create(contributions:
                [SidePrizeFundContributionResponseFactory.Create(sponsorId: "gone", sponsorName: "Closed Lanes")])
        ]));

        // Act
        var cut = Render(FundId);

        // Assert
        cut.Find("#sponsor-0").GetAttribute("value").ShouldBe("Closed Lanes");
    }

    [Fact(DisplayName = "A sponsor on one line should not be offered on another")]
    public async Task AddSponsor_ShouldNotOfferTakenSponsor()
    {
        // Arrange
        var cut = Render(FundId);

        // Act
        await cut.FindAll("button").Single(b => b.TextContent.Trim() == "Add sponsor").ClickAsync();

        // Assert
        var pickers = cut.FindComponents<NebaAutocomplete<string, FundMoneyLines.SponsorChoice>>();
        pickers[0].Instance.Items.ShouldHaveSingleItem();
        pickers[1].Instance.Items.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Removing should first say what goes with the fund")]
    [InlineData(0, "The fund leaves the tournament's page.", TestDisplayName = "No winners")]
    [InlineData(1, "Its 1 saved winner is removed too: Dana Ruiz.", TestDisplayName = "One winner")]
    public async Task Remove_ShouldConfirmThenDelete(int winners, string expected)
    {
        // Arrange
        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create(funds:
        [
            SidePrizeFundResponseFactory.Create(winners: winners == 0 ? [] : [SidePrizeFundWinnerResponseFactory.Create()])
        ]));
        _api.Setup(api => api.DeleteAsync(Id, FundId, It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<IApiResponse>(_responses.Accepted()));
        var cut = Render(FundId);
        await cut.Find("button.remove-fund").ClickAsync();
        cut.FindAll("p").ShouldContain(p => p.TextContent.StartsWith(expected, StringComparison.Ordinal));

        // Act
        await cut.Find("button.confirm-action-modal-confirm").ClickAsync();

        // Assert
        Address.ShouldEndWith(ListAddress);
    }

    [Fact(DisplayName = "An address for a fund that is gone should say so")]
    public void Render_ShouldSayFundGone()
    {
        // Arrange
        // Act
        var cut = Render("01JZ8K3M4N5P6Q7R8S9T0V1W2Z");

        // Assert
        cut.Markup.ShouldContain("That fund is no longer here.");
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<SidePrizeFundEditPage> cut, string text)
        => cut.FindAll("button").Single(b => b.TextContent.Trim() == text);

    [Fact(DisplayName = "A sponsor line should be sent with its money, and a removed line should not")]
    public async Task Save_ShouldSendSponsorLines()
    {
        // Arrange
        CreateSidePrizeFundRequest? sent = null;
        _api.Setup(api => api.CreateAsync(Id, It.IsAny<CreateSidePrizeFundRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, CreateSidePrizeFundRequest request, CancellationToken _) => sent = request)
            .Returns(() => Task.FromResult(_responses.Ok(CreatedSidePrizeFundResponseFactory.Create())));
        var cut = Render();
        FillNewFund(cut, "350");
        await Button(cut, "Add sponsor").ClickAsync();
        var picker = cut.FindComponent<NebaAutocomplete<string, FundMoneyLines.SponsorChoice>>();
        await cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync(SidePrizeFundIds.ValidSponsorId));
        await cut.Find(".sponsor input[type=number]").ChangeAsync(new ChangeEventArgs { Value = "250" });
        await Button(cut, "Add sponsor").ClickAsync();
        cut.FindAll(".sponsor input[type=number]").Select(box => box.GetAttribute("aria-label"))
            .ShouldBe(["Amount from Acme Lanes", "Amount from sponsor 2"]);
        await cut.FindAll(".sponsor button.link")[1].ClickAsync();

        // Act
        await cut.Find("button.save-fund").ClickAsync();

        // Assert
        var line = sent.ShouldNotBeNull().Fund.Contributions.ShouldHaveSingleItem();
        line.SponsorId.ShouldBe(SidePrizeFundIds.ValidSponsorId);
        line.Amount.ShouldBe(250m);
    }

    [Fact(DisplayName = "Places should be added and removed from the end, keeping at least one")]
    public async Task Places_ShouldAddAndRemove()
    {
        // Arrange
        var cut = Render();
        Button(cut, "Remove last place").HasAttribute("disabled").ShouldBeTrue();

        // Act
        await Button(cut, "Add place").ClickAsync();
        var added = cut.FindAll("input[aria-label='2nd place pays']").Count;
        await Button(cut, "Remove last place").ClickAsync();

        // Assert
        added.ShouldBe(1);
        cut.FindAll("input[aria-label='2nd place pays']").ShouldBeEmpty();
        cut.FindAll("input[aria-label='1st place pays']").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A failed load should say why and load on Try again")]
    public async Task Load_ShouldOfferTryAgain()
    {
        // Arrange
        var failure = await _responses.ProblemAsync<SidePrizeFundsResponse>(HttpStatusCode.Conflict, "The funds cannot be read.");
        var loaded = _answer;
        _answer = () => failure;
        var cut = Render(FundId);
        cut.Markup.ShouldContain("The funds cannot be read.");
        _answer = loaded;

        // Act
        await Button(cut, "Try again").ClickAsync();

        // Assert
        cut.FindAll("#fund-name").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A team tournament should say it has no side prize funds")]
    public void Render_ShouldSayTeamsHaveNone()
    {
        // Arrange
        _answer = () => _responses.Ok(SidePrizeFundsResponseFactory.Create(teamSize: 2, funds: []));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Team tournaments have no side prize funds.");
        cut.FindAll("#fund-name").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A refused create should show the API's reason and stay on the page")]
    public async Task Save_ShouldShowCreateRefusal()
    {
        // Arrange
        var refusal = await _responses.ProblemAsync<CreatedSidePrizeFundResponse>(HttpStatusCode.Conflict, "Another fund has that name.");
        _api.Setup(api => api.CreateAsync(Id, It.IsAny<CreateSidePrizeFundRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(refusal));
        var cut = Render();
        FillNewFund(cut, "100");
        var before = Address;

        // Act
        await cut.Find("button.save-fund").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Another fund has that name.");
        Address.ShouldBe(before);
    }

    [Fact(DisplayName = "A failed removal should close the dialog and stay on the page")]
    public async Task Remove_ShouldStay_WhenRefused()
    {
        // Arrange
        var refusal = await _responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Another save is running.");
        _api.Setup(api => api.DeleteAsync(Id, FundId, It.IsAny<CancellationToken>())).Returns(Task.FromResult(refusal));
        var cut = Render(FundId);
        var before = Address;
        await cut.Find("button.remove-fund").ClickAsync();

        // Act
        await cut.Find("button.confirm-action-modal-confirm").ClickAsync();

        // Assert
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        Address.ShouldBe(before);
    }
}