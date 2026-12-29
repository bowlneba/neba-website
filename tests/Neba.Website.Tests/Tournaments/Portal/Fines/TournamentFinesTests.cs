using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.EditFine;
using Neba.Api.Contracts.Fines.GiveFine;
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Fines.WaiveFine;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Fines;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Tournaments.Fines")]
public sealed class TournamentFinesTests : IDisposable
{
    private const string TournamentId = TournamentDetailResponseFactory.ValidId;
    private const string Elsewhere = "01JZ8K3M4N5P6Q7R8S9T0V1W2Z";

    private static readonly DateOnly StartDate = new(2027, 1, 16);
    private static readonly DateOnly EndDate = new(2027, 1, 17);

    private readonly BunitContext _ctx = new();
    private readonly Mock<IFinesApi> _api = new(MockBehavior.Strict);
    private readonly Mock<ITournamentsApi> _tournamentsApi = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();
    private readonly BunitAuthorizationContext _authorization;
    private int _loads;

    public TournamentFinesTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        May(Permissions.ViewFines, Permissions.GiveFines, Permissions.EditFines, Permissions.DeleteFines,
            Permissions.WaiveFines, Permissions.RecordFinePayments);

        _ctx.Services.AddLogging();
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_tournamentsApi.Object);
        _ctx.Services.AddSingleton(_toasts);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 16, 17, 0, 0, TimeSpan.Zero)));
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddScoped<PortalTournamentLoader>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toasts.Dispose();
        _responses.Dispose();
    }

    private void May(params Permissions[] permissions)
    {
        _authorization.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);
        _authorization.SetPolicies([.. permissions.Select(permission => permission.PolicyName)]);
    }

    private static BowlerFineResponse Unpaid(string id = "unpaid", string bowler = "Pell, Marcus", string given = TournamentId)
        => BowlerFineResponseFactory.Create(id: id, bowlerName: bowler, amount: 10m, givenTournamentId: given);

    private static BowlerFineResponse PaidHere
        => BowlerFineResponseFactory.Create(id: "paid", bowlerName: "Haddad, Lena", amount: 5m, status: FineStatusValues.Paid,
            givenTournamentId: TournamentId, paidOn: StartDate, paidTournamentId: TournamentId);

    private void Setup(TournamentStatus? status = null, string address = TournamentId,
        BowlerFineResponse[]? here = null, BowlerFineResponse[]? outstanding = null)
    {
        _tournamentsApi.Setup(x => x.GetTournamentAsync(address, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(TournamentDetailResponseFactory.Create(
                startDate: StartDate, endDate: EndDate, status: status)));
        _tournamentsApi.Setup(x => x.ListSquadsAsync(address, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<SquadResponse> { Items = [SquadResponseFactory.Create()] }));
        _api.Setup(x => x.ListTournamentFinesAsync(address, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                _loads++;
                return _responses.Ok(new CollectionResponse<BowlerFineResponse> { Items = here ?? [Unpaid(), PaidHere] });
            });
        _api.Setup(x => x.ListOutstandingFinesAsync(address, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<BowlerFineResponse> { Items = outstanding ?? [] }));
    }

    private IRenderedComponent<TournamentFines> Render(string address = TournamentId)
        => _ctx.Render<TournamentFines>(parameters => parameters.Add(c => c.Id, address));

    private static IEnumerable<string> ButtonsOf(IRenderedComponent<TournamentFines> cut)
        => cut.FindAll(".fine-row .fine-button").Select(button => button.FirstChild!.TextContent.Trim());

    private static Task PressAsync(IRenderedComponent<TournamentFines> cut, string text)
        => cut.FindAll(".fine-row .fine-button").First(button => button.FirstChild!.TextContent.Trim() == text).ClickAsync();

    [Fact(DisplayName = "A new tournament ID on the same page should load that tournament's fines")]
    public void Render_ShouldLoadAgain_WhenTournamentIdChanges()
    {
        // Arrange
        const string other = "01JX0000000000000000000999";
        Setup();
        Setup(address: other, here: [Unpaid("other", "Abbott, Jo", other)]);
        var cut = Render();

        // Act
        cut.Render(parameters => parameters.Add(c => c.Id, other));

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".fine-row-title").Select(title => title.TextContent).ShouldBe(["Abbott, Jo"]));
    }

    [Fact(DisplayName = "Unpaid fines and paid or waived fines should be listed apart, each once")]
    public void Render_ShouldListEachFineOnce()
    {
        // Arrange
        Setup(here: [Unpaid(), PaidHere], outstanding: [Unpaid(), Unpaid("other", "Abbott, Jo", Elsewhere)]);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".fine-row-title").Select(title => title.TextContent).ShouldBe(["Abbott, Jo", "Pell, Marcus", "Haddad, Lena"]);
        cut.FindAll(".fine-section-summary").Select(summary => summary.TextContent).ShouldBe(
            ["2 fines, $20.00. Includes fines from other tournaments owed by bowlers registered here.", "$5.00 paid here"]);
    }

    [Theory(DisplayName = "Buttons should follow the permissions")]
    [InlineData(null, "", TestDisplayName = "view only")]
    [InlineData("Fines.Edit", "Change", TestDisplayName = "edit")]
    [InlineData("Fines.Waive", "Waive", TestDisplayName = "waive")]
    [InlineData("Fines.Delete", "Delete", TestDisplayName = "delete")]
    [InlineData("Fines.RecordPayment", "Mark paid,Undo payment", TestDisplayName = "record payment")]
    public void Buttons_ShouldFollowPermissions(string? permission, string expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(expected);
        May([Permissions.ViewFines, .. Permissions.List.Where(candidate => candidate.Value == permission)]);
        Setup();

        // Act
        var cut = Render();

        // Assert
        ButtonsOf(cut).ShouldBe(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
        cut.FindAll(".blockable").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A fine from another tournament should offer only Mark paid")]
    public void Buttons_ShouldOfferOnlyMarkPaid_ForAFineFromElsewhere()
    {
        // Arrange
        Setup(here: [], outstanding: [Unpaid(given: Elsewhere)]);

        // Act
        var cut = Render();

        // Assert
        ButtonsOf(cut).ShouldBe(["Mark paid"]);
    }

    [Fact(DisplayName = "A complete tournament should block payments, say why and point to the Management Portal")]
    public void Buttons_ShouldBeBlocked_WhenTheTournamentIsComplete()
    {
        // Arrange
        Setup(TournamentStatus.Completed);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".fine-button-off").Select(button => button.FirstChild!.TextContent.Trim()).ShouldBe(["Mark paid", "Undo payment"]);
        cut.Find("#why-no-pay").TextContent.ShouldContain("payments here are closed");
        cut.Find("#why-no-pay a").GetAttribute("href").ShouldNotBeNullOrEmpty();
        cut.Find("#why-no-undo").TextContent.ShouldContain("can't be undone");
        cut.Find(".blockable button").HasAttribute("aria-disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "An address with the ID in lower case should still treat its fines as given here")]
    public void Render_ShouldUseTheApiSpellingOfTheId()
    {
        // Arrange
        const string address = "01jstx1234567890abcdefghij";
        Setup(address: address);

        // Act
        var cut = Render(address);

        // Assert
        ButtonsOf(cut).ShouldBe(["Mark paid", "Change", "Waive", "Delete", "Undo payment"]);
    }

    [Fact(DisplayName = "A failed load should say so, show no rows and offer to try again")]
    public async Task Load_ShouldOfferToTryAgain()
    {
        // Arrange
        Setup();
        _api.SetupSequence(x => x.ListOutstandingFinesAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<CollectionResponse<BowlerFineResponse>>(HttpStatusCode.BadRequest))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<BowlerFineResponse> { Items = [] }));
        var cut = Render();
        var alert = cut.Find("[role=alert] p").TextContent;
        var rows = cut.FindAll(".fine-row").Count;

        // Act
        await cut.Find("[role=alert] button").ClickAsync();

        // Assert
        alert.ShouldBe("The fines could not be loaded.");
        rows.ShouldBe(0);
        cut.FindAll(".fine-row").Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Giving a fine should send it for this tournament and load again")]
    public async Task Give_ShouldSendTheFine()
    {
        // Arrange
        Setup();
        GiveFineRequest? sent = null;
        _api.Setup(x => x.GiveFineAsync(TournamentId, It.IsAny<GiveFineRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, GiveFineRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(_responses.Ok(GivenFineResponseFactory.Create()));
        var cut = Render();
        await cut.Find(".blockable button").ClickAsync();
        var fine = BowlerFineInputFactory.Create();

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<FineFormModal>().Instance.OnSaveAsync(new("bowler", "Abbott, Jo", fine)));

        // Assert
        sent.ShouldBe(new GiveFineRequest { TournamentId = TournamentId, BowlerId = "bowler", Fine = fine });
        _loads.ShouldBe(2);
        cut.FindComponents<FineFormModal>().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Changing a fine should send its version and load again")]
    public async Task Change_ShouldSendTheFine()
    {
        // Arrange
        Setup();
        EditFineRequest? sent = null;
        _api.Setup(x => x.EditFineAsync("unpaid", It.IsAny<EditFineRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, EditFineRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await PressAsync(cut, "Change");
        var fine = BowlerFineInputFactory.Create();

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<FineFormModal>().Instance.OnSaveAsync(new("bowler", "Abbott, Jo", fine)));

        // Assert
        sent.ShouldBe(new EditFineRequest { FineId = "unpaid", Version = BowlerFineResponseFactory.ValidVersion, Fine = fine });
        _loads.ShouldBe(2);
    }

    [Fact(DisplayName = "Marking a fine paid should send this tournament and the squad, and load again")]
    public async Task MarkPaid_ShouldSendThePayment()
    {
        // Arrange
        Setup();
        RecordFinePaymentRequest? sent = null;
        _api.Setup(x => x.RecordFinePaymentAsync("unpaid", It.IsAny<RecordFinePaymentRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, RecordFinePaymentRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await PressAsync(cut, "Mark paid");

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<MarkFinePaidModal>().Instance.OnSaveAsync(new(StartDate, "squad")));

        // Assert
        sent.ShouldBe(new RecordFinePaymentRequest
        {
            FineId = "unpaid",
            Version = BowlerFineResponseFactory.ValidVersion,
            Payment = new FinePaymentInput { PaidOn = StartDate, TournamentId = TournamentId, SquadId = "squad" },
        });
        _loads.ShouldBe(2);
    }

    [Fact(DisplayName = "Waiving a fine should send the reason and load again")]
    public async Task Waive_ShouldSendTheReason()
    {
        // Arrange
        Setup();
        WaiveFineRequest? sent = null;
        _api.Setup(x => x.WaiveFineAsync("unpaid", It.IsAny<WaiveFineRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, WaiveFineRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await PressAsync(cut, "Waive");

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<WaiveFineModal>().Instance.OnSaveAsync("Director's call"));

        // Assert
        sent.ShouldBe(new WaiveFineRequest
        {
            FineId = "unpaid",
            Version = BowlerFineResponseFactory.ValidVersion,
            Waiver = new FineWaiverInput { Reason = "Director's call" },
        });
        _loads.ShouldBe(2);
    }

    [Theory(DisplayName = "Deleting a fine and undoing a payment should ask first, then send the version and load again")]
    [InlineData("Delete", "Delete fine", TestDisplayName = "delete")]
    [InlineData("Undo payment", "Undo payment", TestDisplayName = "undo")]
    public async Task Confirm_ShouldSendTheVersion(string button, string confirm)
    {
        // Arrange
        Setup();
        _api.Setup(x => x.DeleteFineAsync("unpaid", BowlerFineResponseFactory.ValidVersion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Accepted());
        _api.Setup(x => x.UndoFinePaymentAsync("paid", BowlerFineResponseFactory.ValidVersion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await PressAsync(cut, button);
        var loadsBeforeConfirming = _loads;

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<ConfirmFineModal>().Instance.OnConfirmAsync());

        // Assert
        cut.FindComponents<ConfirmFineModal>().ShouldBeEmpty();
        loadsBeforeConfirming.ShouldBe(1);
        _loads.ShouldBe(2);
        _api.Invocations.Count(call => call.Method.Name == (confirm == "Delete fine" ? "DeleteFineAsync" : "UndoFinePaymentAsync"))
            .ShouldBe(1);
    }
}