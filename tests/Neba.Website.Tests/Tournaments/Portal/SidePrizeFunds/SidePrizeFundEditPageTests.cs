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
}
