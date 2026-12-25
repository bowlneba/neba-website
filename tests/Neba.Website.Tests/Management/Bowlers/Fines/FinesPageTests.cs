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
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Security;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.Bowlers.Fines;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Fines;

[UnitTest]
[Component("Website.Management.Fines")]
public sealed class FinesPageTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly Mock<IFinesApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();
    private readonly BunitAuthorizationContext _authorization;
    private readonly List<(int Year, string? Status, int Page)> _calls = [];

    public FinesPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        MayRecordPayment(true);

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_toasts);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 3, 1, 17, 0, 0, TimeSpan.Zero)));
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toasts.Dispose();
        _responses.Dispose();
    }

    private NavigationManager Navigation => _ctx.Services.GetRequiredService<NavigationManager>();

    private void MayRecordPayment(bool may)
        => _authorization.SetClaims(may
            ? [new Claim(Permissions.ClaimType, Permissions.RecordFinePayments.Value)]
            : [new Claim(Permissions.ClaimType, Permissions.ViewFines.Value)]);

    private void SetupList(int totalItems, params BowlerFineResponse[] fines)
        => _api.Setup(x => x.ListFinesAsync(
                It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, string? status, int page, int pageSize, CancellationToken _) =>
            {
                _calls.Add((year, status, page));
                return Task.FromResult<IApiResponse<PaginationResponse<BowlerFineResponse>>>(_responses.Ok(
                    PaginationResponseFactory.Create<BowlerFineResponse>(
                        fines, totalItems: totalItems, pageNumber: page, pageSize: pageSize)));
            });

    private IRenderedComponent<FinesPage> Render(string query = "")
    {
        Navigation.NavigateTo(FinesModule.Route + query);

        return _ctx.Render<FinesPage>();
    }

    private static Task PressAsync(IRenderedComponent<FinesPage> cut, string text)
        => cut.FindAll("button").First(button => button.FirstChild!.TextContent.Trim() == text).ClickAsync();

    [Fact(DisplayName = "The page should ask for what the address says")]
    public void Render_ShouldReadTheAddress()
    {
        // Arrange
        SetupList(60, BowlerFineResponseFactory.Create());

        // Act
        var cut = Render("?status=Paid&year=2026&page=2");

        // Assert
        _calls.ShouldBe([(2026, "Paid", 2)]);
        cut.Find(".fines-tabs a[aria-current=page]").TextContent.ShouldBe("Paid");
        cut.Find(".fines-year select").GetAttribute("value").ShouldBe("2026");
    }

    [Fact(DisplayName = "Choosing a year should write it in the address")]
    public async Task ChooseYear_ShouldNavigate()
    {
        // Arrange
        SetupList(1, BowlerFineResponseFactory.Create());
        var cut = Render();

        // Act
        await cut.Find(".fines-year select").ChangeAsync(new() { Value = "2026" });

        // Assert
        Navigation.Uri.ShouldEndWith("/management/fines?year=2026");
    }

    [Fact(DisplayName = "The unpaid list should say it is from every year and offer no year")]
    public void Render_ShouldSayEveryYear_ForUnpaid()
    {
        // Arrange
        SetupList(1, BowlerFineResponseFactory.Create());

        // Act
        var cut = Render("?status=Unpaid");

        // Assert
        cut.Find(".fines-tools").TextContent.ShouldContain("From every year");
        cut.FindAll(".fines-year").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A page past the end should go to the last page")]
    public void Load_ShouldGoToTheLastPage()
    {
        // Arrange
        SetupList(30, BowlerFineResponseFactory.Create());

        // Act
        var cut = Render("?page=9");

        // Assert
        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/management/fines?page=2"));
    }

    [Fact(DisplayName = "No fines should say so")]
    public void Render_ShouldSayNothingToShow()
    {
        // Arrange
        SetupList(0);

        // Act
        var cut = Render();

        // Assert
        cut.Find(".mgmt-state").TextContent.ShouldContain("No fines in ");
    }

    [Fact(DisplayName = "A failed load should offer to try again")]
    public async Task Load_ShouldOfferRetry_WhenItFails()
    {
        // Arrange
        _api.Setup(x => x.ListFinesAsync(
                It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<PaginationResponse<BowlerFineResponse>>(HttpStatusCode.BadRequest));
        var cut = Render();
        SetupList(1, BowlerFineResponseFactory.Create());

        // Act
        await PressAsync(cut, "Try again");

        // Assert
        cut.FindAll(".fines-table tbody tr").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Undo should show only for a payment made between tournaments")]
    public void Rows_ShouldOfferUndo_OnlyBetweenTournaments()
    {
        // Arrange
        SetupList(3,
            BowlerFineResponseFactory.Create(id: "unpaid"),
            BowlerFineResponseFactory.Create(id: "mail", status: FineStatusValues.Paid, paidOn: new DateOnly(2027, 1, 20)),
            BowlerFineResponseFactory.Create(
                id: "squad", status: FineStatusValues.Paid, paidOn: new DateOnly(2027, 1, 9),
                paidTournamentId: BowlerFineResponseFactory.ValidId, paidTournamentName: "January Singles"));

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".fines-table .fine-button").Select(button => button.FirstChild!.TextContent.Trim())
            .ShouldBe(["Mark paid", "Undo payment"]);
    }

    [Fact(DisplayName = "Without the payment permission there should be no buttons")]
    public void Rows_ShouldHaveNoButtons_WithoutPermission()
    {
        // Arrange
        MayRecordPayment(false);
        SetupList(1, BowlerFineResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".fine-button").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Marking a fine paid should send today's date with no tournament and load again")]
    public async Task MarkPaid_ShouldSendAndReload()
    {
        // Arrange
        SetupList(1, BowlerFineResponseFactory.Create(version: 7));
        RecordFinePaymentRequest? sent = null;
        _api.Setup(x => x.RecordFinePaymentAsync(
                BowlerFineResponseFactory.ValidId, It.IsAny<RecordFinePaymentRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, RecordFinePaymentRequest, CancellationToken>((_, request, _) => sent = request)
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await PressAsync(cut, "Mark paid");

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        sent.ShouldNotBeNull();
        sent.Version.ShouldBe(7u);
        sent.Payment.PaidOn.ShouldBe(new DateOnly(2027, 3, 1));
        sent.Payment.TournamentId.ShouldBeNull();
        _calls.Count.ShouldBe(2);
        cut.FindAll(".fine-dialog-save").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A change of address should close the open dialog")]
    public async Task AddressChange_ShouldCloseTheDialog()
    {
        // Arrange
        SetupList(1, BowlerFineResponseFactory.Create());
        var cut = Render();
        await PressAsync(cut, "Mark paid");

        // Act
        await cut.InvokeAsync(() => Navigation.NavigateTo(FinesModule.Route + "?status=Paid"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".fine-dialog-save").ShouldBeEmpty());
    }

    [Fact(DisplayName = "Undoing a payment should send the version and load again")]
    public async Task Undo_ShouldSendAndReload()
    {
        // Arrange
        SetupList(1, BowlerFineResponseFactory.Create(
            status: FineStatusValues.Paid, paidOn: new DateOnly(2027, 1, 20), version: 7));
        _api.Setup(x => x.UndoFinePaymentAsync(BowlerFineResponseFactory.ValidId, 7u, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await PressAsync(cut, "Undo payment");

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        _calls.Count.ShouldBe(2);
        cut.FindAll(".confirm-action-modal-confirm").ShouldBeEmpty();
    }
}