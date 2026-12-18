using System.Net;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.Pay;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

/// <summary>
/// Renders the Pay page against a strict ITaxReportingApi and IBowlersApi. The clock is January 10, 2027, so the
/// default year is 2026. Years, pay (empty year) and the entry count (two final tournaments, 100 entries) have defaults
/// for any year; each test replaces what it needs. Pay never asks for a two-factor code, so there is no ISecurityApi.
/// Copy and selectors marked GUESS come from the confirmed mockup or the plan, not from page code: change them here.
/// </summary>
internal sealed class TaxPayHost : IDisposable
{
    public const int Year = 2026;
    public const int LastYear = 2025;

    public const string Pat = "01JSTP00000000000000000001";
    public const string Tri = "01JSTP00000000000000000002";
    public const string Devon = "01JSTP00000000000000000003";
    public const string Luis = "01JSTP00000000000000000004";
    public const string Alex = "01JSTP00000000000000000005"; // found by the picker; has no amount yet

    public const string PatName = "Kowalski, Pat";
    public const string TriName = "Nguyen, Tri";
    public const string DevonName = "Larose, Devon";
    public const string LuisName = "Ibarra, Luis";
    public const string AlexName = "Alex Hwang";

    /// <summary>The default entry count: two final tournaments.</summary>
    public const int Total = 100;

    // Verified selectors (TaxYearPicker, ManagementPageHeader, ConfirmActionModal, NebaAutocomplete, BlockableButton).
    public const string YearPicker = "select[aria-label='Tax year']";
    public const string Header = ".page-head";
    public const string Confirm = "button.confirm-action-modal-confirm";
    public const string CancelDialog = "button.confirm-action-modal-cancel";
    public const string Option = ".neba-autocomplete-option";
    public const string BlockedReason = ".blockable-reason";

    // GUESS: ids the page code gives its fields.
    public const string PickerInput = "#pay-bowler";
    public const string AddAmountInput = "#pay-add-amount";
    public const string RateInput = "#pay-rate";

    // Button text, from the mockup (pay.js).
    public const string AddButton = "Add person";
    public const string CompleteButton = "Mark pay complete";
    public const string StartButton = "Start from last year";

    // Page wording. Source: plan "Page behavior" or the mockup.
    public const string ReloadedText = "This changed while you were working. The page was reloaded. Check it, then try again.";
    public const string NoPermissionText = "You do not have permission to do this.";
    public const string MaybeSentText = "It may or may not have gone through. Reload and check the list.";
    public const string NotFoundText = "That bowler was not found."; // the page's own text for any 404
    public const string AmountErrorText = "Enter an amount above $0.00."; // mockup editErr; GUESS that every entry point uses it
    public const string ReopenedText = "Pay is open again. Mark it complete when you are done.";
    public const string NotSavedYet = "Not saved yet";

    private readonly Dictionary<int, Func<Task<IApiResponse<TaxPayResponse>>>> _pay = [];
    private readonly Dictionary<int, Func<Task<IApiResponse<TaxPayEntryCountResponse>>>> _counts = [];

    public TaxPayHost(bool canEnter = true)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var auth = Ctx.AddAuthorization();
        auth.SetAuthorized("staff");
        List<string> policies = [];
        if (canEnter) { policies.Add(Permissions.EnterTaxPay.PolicyName); }
        auth.SetPolicies([.. policies]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(Bowlers.Object);
        Ctx.Services.AddSingleton<ToastService>();
        Ctx.Services.AddSingleton<TimeProvider>(Time);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(new CollectionResponse<TaxYearResponse>
            {
                Items =
                [
                    TaxYearResponseFactory.Create(year: Year, isCurrent: true),
                    TaxYearResponseFactory.Create(year: LastYear, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
                ],
            }));

        Api.Setup(x => x.GetTaxPayAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) =>
            {
                PayCalls.Add(year);
                return _pay.TryGetValue(year, out var answer)
                    ? answer()
                    : Task.FromResult(Ok(TaxPayResponseFactory.Create(year: year)));
            });

        Api.Setup(x => x.GetTaxPayEntryCountAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) =>
            {
                CountCalls.Add(year);
                return _counts.TryGetValue(year, out var answer)
                    ? answer()
                    : Task.FromResult(Ok(Count(year, Line("Spring Open", 40), Line("Fall Open", 60))));
            });
    }

    public BunitContext Ctx { get; } = new();
    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);
    public Mock<IBowlersApi> Bowlers { get; } = new(MockBehavior.Strict);
    public ApiResponses Responses { get; } = new();
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

    public List<int> PayCalls { get; } = [];
    public List<int> CountCalls { get; } = [];
    public List<(int Year, string BowlerId, SetTaxPayAmountRequest Request)> Saves { get; } = [];
    public List<(int Year, string BowlerId, uint Version)> Removes { get; } = [];
    public List<(int Year, MarkTaxPayCompleteRequest Request)> Completions { get; } = [];

    public ToastService Toasts => Ctx.Services.GetRequiredService<ToastService>();
    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    public IApiResponse<T> Ok<T>(T content)
        where T : class
        => Responses.Ok(content);

    // ---- setups -------------------------------------------------------------------------------------------------

    /// <summary>The loads of <paramref name="year"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupPay(int year, params IApiResponse<TaxPayResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxPayResponse>>(responses);
        _pay[year] = () => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupPay(int year, Func<Task<IApiResponse<TaxPayResponse>>> respond) => _pay[year] = respond;

    public void SetupCount(int year, params IApiResponse<TaxPayEntryCountResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxPayEntryCountResponse>>(responses);
        _counts[year] = () => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupCount(int year, Func<Task<IApiResponse<TaxPayEntryCountResponse>>> respond) => _counts[year] = respond;

    public void SetupSearch(string term, params BowlerSearchResponse[] found)
        => Bowlers.Setup(x => x.SearchBowlersAsync(term, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(new CollectionResponse<BowlerSearchResponse> { Items = found }));

    public void SetupSave(Func<Task<IApiResponse<SetTaxPayAmountResponse>>> respond)
        => Api.Setup(x => x.SetTaxPayAmountAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<SetTaxPayAmountRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int year, string bowlerId, SetTaxPayAmountRequest request, CancellationToken _) =>
            {
                Saves.Add((year, bowlerId, request));
                return respond();
            });

    public void SetupSaveOk(bool yearReopened = false)
        => SetupSave(() => Task.FromResult(Ok(SetTaxPayAmountResponseFactory.Create(yearReopened: yearReopened))));

    public void SetupRemove(Func<Task<IApiResponse>> respond)
        => Api.Setup(x => x.RemoveTaxPayAmountAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<uint>(), It.IsAny<CancellationToken>()))
            .Returns((int year, string bowlerId, uint version, CancellationToken _) =>
            {
                Removes.Add((year, bowlerId, version));
                return respond();
            });

    public void SetupComplete(Func<Task<IApiResponse<MarkTaxPayCompleteResponse>>> respond)
        => Api.Setup(x => x.MarkTaxPayCompleteAsync(
                It.IsAny<int>(), It.IsAny<MarkTaxPayCompleteRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int year, MarkTaxPayCompleteRequest request, CancellationToken _) =>
            {
                Completions.Add((year, request));
                return respond();
            });

    // ---- rendering ----------------------------------------------------------------------------------------------

    public IRenderedComponent<TaxPayPage> Render(string query = "?year=2026")
    {
        Navigation.NavigateTo(TaxPayModule.Route + query);
        return Ctx.Render<TaxPayPage>();
    }

    /// <summary>Renders while the address belongs to another page, as when the router has already moved on.</summary>
    public IRenderedComponent<TaxPayPage> RenderAt(string path)
    {
        Navigation.NavigateTo(path);
        return Ctx.Render<TaxPayPage>();
    }

    // ---- builders -----------------------------------------------------------------------------------------------

    public static TaxPayAmountResponse Payee(
        string id, string name, decimal amount, uint version = 1, bool changed = false, bool deceased = false,
        string? returnStatus = null, bool needsCorrection = false)
        => TaxPayAmountResponseFactory.Create(
            amount: amount, version: version, isCountChanged: changed, canBeChosen: !deceased,
            returnStatus: returnStatus, needsCorrection: needsCorrection) with
        {
            BowlerId = id,
            BowlerName = name,
        };

    public static TaxPayResponse PayFor(int year, params TaxPayAmountResponse[] amounts)
        => TaxPayResponseFactory.Create(year: year, amounts: amounts);

    public static TaxPayResponse PayOf(params TaxPayAmountResponse[] amounts) => PayFor(Year, amounts);

    public static TaxPayResponse Completed(params TaxPayAmountResponse[] amounts)
        => TaxPayResponseFactory.Create(year: Year, isComplete: true, amounts: amounts);

    public static TaxPayTournamentEntryResponse Line(
        string name, int? entries, string? gap = null, TournamentType? type = null, string? source = null)
        => TaxPayTournamentEntryResponseFactory.Create(name: name, entries: entries, gap: gap, type: type, source: source);

    public static TaxPayEntryCountResponse Count(int year, params TaxPayTournamentEntryResponse[] lines)
        => TaxPayEntryCountResponseFactory.Create(year: year, tournaments: lines);

    public static TaxPayEntryCountResponse Count(params TaxPayTournamentEntryResponse[] lines) => Count(Year, lines);

    /// <summary>One final line and one not finished, one Baker with no count: not final, 40 entries.</summary>
    public static TaxPayEntryCountResponse NotFinal()
        => Count(
            Line("Spring Open", 40),
            Line("Fall Singles", 0, gap: TaxPayCountGapValues.Unfinished),
            Line("Baker Classic", null, gap: TaxPayCountGapValues.CountMissing, type: TournamentType.Baker));

    public static BowlerSearchResponse Found(string id, string name)
        => BowlerSearchResponseFactory.Create(bowlerId: id, name: name, usbcId: null);

    // ---- reading the page ---------------------------------------------------------------------------------------

    public static string Text(IRenderedComponent<TaxPayPage> cut) => string.Concat(cut.Nodes.Select(node => node.TextContent));

    public static string HeaderText(IRenderedComponent<TaxPayPage> cut) => cut.Find(Header).TextContent;

    public static IReadOnlyList<string> Alerts(IRenderedComponent<TaxPayPage> cut)
        => [.. cut.FindAll("[role=alert]").Select(alert => alert.TextContent)];

    public static IElement PeopleTable(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll("table").Single(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Bowler");

    public static IElement CountTable(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll("table").Single(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Ended");

    public static bool HasPeopleTable(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll("table").Any(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Bowler");

    public static IElement Row(IRenderedComponent<TaxPayPage> cut, string name)
        => PeopleTable(cut).QuerySelectorAll("tbody tr").Single(row => row.TextContent.Contains(name, StringComparison.Ordinal));

    public static IReadOnlyList<string> RowNames(IRenderedComponent<TaxPayPage> cut)
        => [.. PeopleTable(cut).QuerySelectorAll("tbody tr").Select(row => row.QuerySelector("td")!.TextContent.Replace(NotSavedYet, string.Empty, StringComparison.Ordinal).Trim())];

    public static IElement AmountInput(IRenderedComponent<TaxPayPage> cut, string name)
        => cut.Find($"input[aria-label='Amount for {name}']");

    public static string AmountValue(IRenderedComponent<TaxPayPage> cut, string name)
        => AmountInput(cut, name).GetAttribute("value") ?? string.Empty;

    public static IElement PageButton(IRenderedComponent<TaxPayPage> cut, string text)
        => cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    public static bool IsDirty(IRenderedComponent<TaxPayPage> cut) => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    public static bool IsBlocked(IElement button) => button.GetAttribute("aria-disabled") == "true";

    // ---- gestures -----------------------------------------------------------------------------------------------

    public static Task ClickAsync(IRenderedComponent<TaxPayPage> cut, string text) => PageButton(cut, text).ClickAsync(new());

    public static Task ClickRowAsync(IRenderedComponent<TaxPayPage> cut, string name, string label)
        => Row(cut, name).QuerySelectorAll("button").Single(button => button.TextContent.Trim() == label).ClickAsync(new());

    public static Task TypeAsync(IRenderedComponent<TaxPayPage> cut, string selector, string text)
        => cut.Find(selector).InputAsync(new ChangeEventArgs { Value = text });

    public static Task TypeAmountAsync(IRenderedComponent<TaxPayPage> cut, string name, string text)
        => AmountInput(cut, name).InputAsync(new ChangeEventArgs { Value = text });

    public static Task ConfirmAsync(IRenderedComponent<TaxPayPage> cut) => cut.Find(Confirm).ClickAsync(new());

    public static Task CancelDialogAsync(IRenderedComponent<TaxPayPage> cut) => cut.Find(CancelDialog).ClickAsync(new());

    /// <summary>Types a search, lets the 300 ms wait pass, and picks the option with <paramref name="name"/>.</summary>
    public async Task PickAsync(IRenderedComponent<TaxPayPage> cut, string term, string name)
    {
        await cut.InvokeAsync(() => cut.Find(PickerInput).TriggerEvent("onfocus", new FocusEventArgs()));
        await cut.InvokeAsync(() => cut.Find(PickerInput).Input(term));
        Time.Advance(TimeSpan.FromMilliseconds(300));
        await cut.WaitForAssertionAsync(() => cut.FindAll(Option)
            .ShouldContain(option => option.TextContent.Contains(name, StringComparison.Ordinal)));
        await cut.FindAll(Option).First(option => option.TextContent.Contains(name, StringComparison.Ordinal)).ClickAsync(new());
    }

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}
