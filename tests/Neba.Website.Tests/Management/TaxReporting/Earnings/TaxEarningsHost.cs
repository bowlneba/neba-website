using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

/// <summary>
/// Renders the 1099 Earnings page against a strict ITaxReportingApi. ApiExecutor turns a call with no setup into a
/// Failure, so every call the page makes has a default: 2026 (current) and 2025, each year's figures, a ready year and
/// an empty list. Tests replace what they need.
/// </summary>
internal sealed class TaxEarningsHost : IDisposable
{
    public const int CurrentYear = 2026;
    public const int PriorYear = 2025;

    public const string YearPicker = "select[aria-label='Tax year']";
    public const string FilterSelect = "select[aria-label=Show]";
    public const string Pill = "button.ready-toggle";
    public const string RowButton = "button.earn-toggle";
    public const string HeaderLine = ".page-head p";

    private const int PageSize = 25;

    public TaxEarningsHost()
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Auth = Ctx.AddAuthorization();
        Auth.SetAuthorized("staff");
        Auth.SetPolicies(Permissions.VerifyTin.PolicyName);

        Ctx.Services.AddSingleton<ToastService>();
        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(Bowlers.Object);
        Ctx.Services.AddSingleton<TimeProvider>(Time);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        SetupYears(
            TaxYearResponseFactory.Create(year: CurrentYear, isCurrent: true),
            TaxYearResponseFactory.Create(year: PriorYear, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false));

        Api.Setup(x => x.GetTaxYearAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) => Task.FromResult(Responses.Ok(year == PriorYear
                ? TaxYearDetailResponseFactory.Create(year: year, thresholdAmount: TaxYearResponseFactory.Threshold2025)
                : TaxYearDetailResponseFactory.Create(year: year))));

        SetupReadiness(year => Task.FromResult(Responses.Ok(TaxYearReadinessResponseFactory.Create(year: year))));
        SetupRows();
        SetupCounts(12);
        Api.Setup(x => x.GetTaxProfileCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(TaxProfileCountsResponseFactory.Create()));
        SetupDifferences();
    }

    public BunitAuthorizationContext Auth { get; }

    /// <summary>The count loads return these checkable counts in order, then repeat the last.</summary>
    public void SetupCounts(params int[] checkable)
    {
        var queue = new Queue<int>(checkable);
        Api.Setup(x => x.GetYearlyEarningsCountsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int year, CancellationToken _) => Responses.Ok(
                YearlyEarningsCountsResponseFactory.Create(year: year) with
                {
                    TinCheckableCount = queue.Count > 1 ? queue.Dequeue() : queue.Peek(),
                }));
    }

    public void SetupDifferences(params TinDifferenceResponse[] rows)
        => Api.Setup(x => x.ListTinDifferencesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(new CollectionResponse<TinDifferenceResponse> { Items = rows }));

    public BunitContext Ctx { get; } = new();

    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);

    public ApiResponses Responses { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public Mock<IBowlersApi> Bowlers { get; } = new(MockBehavior.Strict);

    public List<string?> TinStatusCalls { get; } = [];

    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    /// <summary>Every navigation, newest first, with its options (replace or push).</summary>
    public IEnumerable<NavigationHistory> History => ((BunitNavigationManager)Navigation).History;

    public List<(int Year, string? Filter, int Page, CancellationToken Token)> ListCalls { get; } = [];

    public List<(int Year, CancellationToken Token)> ReadinessCalls { get; } = [];

    public List<int> SummaryCalls { get; } = [];

    public List<(int Year, string BowlerId, CancellationToken Token)> SourceCalls { get; } = [];

    public void SetupYears(params TaxYearResponse[] years)
        => SetupYearAnswers(Responses.Ok(new CollectionResponse<TaxYearResponse> { Items = years }));

    /// <summary>The year loads return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupYearAnswers(params IApiResponse<CollectionResponse<TaxYearResponse>>[] responses)
    {
        var queue = new Queue<IApiResponse<CollectionResponse<TaxYearResponse>>>(responses);
        Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupSummary(TaxYearDetailResponse summary) => SetupSummary(summary.Year, Responses.Ok(summary));

    /// <summary>The figures for <paramref name="year"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupSummary(int year, params IApiResponse<TaxYearDetailResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxYearDetailResponse>>(responses);
        Api.Setup(x => x.GetTaxYearAsync(year, It.IsAny<CancellationToken>()))
            .Returns((int asked, CancellationToken _) =>
            {
                SummaryCalls.Add(asked);
                return Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
            });
    }

    public void SetupReadiness(Func<int, Task<IApiResponse<TaxYearReadinessResponse>>> respond)
        => Api.Setup(x => x.GetTaxYearReadinessAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken token) =>
            {
                ReadinessCalls.Add((year, token));
                return respond(year);
            });

    /// <summary>Readiness returns <paramref name="responses"/> in order, then repeats the last.</summary>
    public void SetupReadiness(params IApiResponse<TaxYearReadinessResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxYearReadinessResponse>>(responses);
        SetupReadiness(_ => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek()));
    }

    public void SetupLists(
        Func<int, string?, int, Task<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>> respond)
        => Api.Setup(x => x.ListYearlyEarningsAsync(
                It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<int>(), PageSize, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns((int year, string? filter, int page, int _, string? tinStatus, CancellationToken token) =>
            {
                ListCalls.Add((year, filter, page, token));
                TinStatusCalls.Add(tinStatus);
                return respond(year, filter, page);
            });

    /// <summary>Every list call returns these rows as the only page.</summary>
    public void SetupRows(params YearlyEarningsListItemResponse[] rows)
    {
        var response = Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>(rows));
        SetupLists((_, _, _) => Task.FromResult(response));
    }

    /// <summary>Every list call returns these rows on the page it asked for, out of <paramref name="totalItems"/>.</summary>
    public void SetupPages(int totalItems, params YearlyEarningsListItemResponse[] rows)
        => SetupLists((_, _, page) => Task.FromResult(Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>(rows, totalItems: totalItems, pageNumber: page))));

    /// <summary>The source loads of <paramref name="bowlerId"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupSources(string bowlerId, params IApiResponse<BowlerYearlyEarningsResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<BowlerYearlyEarningsResponse>>(responses);
        SetupSources(bowlerId, () => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek()));
    }

    public void SetupSources(YearlyEarningsListItemResponse row) => SetupSources(row.BowlerId, Responses.Ok(SourcesFor(row)));

    public void SetupSources(string bowlerId, Func<Task<IApiResponse<BowlerYearlyEarningsResponse>>> respond)
        => Api.Setup(x => x.GetBowlerYearlyEarningsAsync(It.IsAny<int>(), bowlerId, It.IsAny<CancellationToken>()))
            .Returns((int year, string id, CancellationToken token) =>
            {
                SourceCalls.Add((year, id, token));
                return respond();
            });

    /// <summary>Renders at the page's address with <paramref name="query"/>, such as "?year=2026&amp;filter=leftOut".</summary>
    public IRenderedComponent<YearlyEarnings> Render(string query = "")
    {
        Navigation.NavigateTo(TaxEarningsModule.Route + query);

        return Ctx.Render<YearlyEarnings>();
    }

    public static YearlyEarningsListItemResponse Row(
        string name = YearlyEarningsListItemResponseFactory.ValidBowlerName, decimal? total = null)
        => YearlyEarningsListItemResponseFactory.Create(bowlerName: name, total: total);

    public static BowlerYearlyEarningsResponse SourcesFor(YearlyEarningsListItemResponse row)
        => BowlerYearlyEarningsResponseFactory.Create(bowlerId: new BowlerId(row.BowlerId), bowlerName: row.BowlerName);

    public static TaxYearReadinessResponse NotReady(int year)
        => TaxYearReadinessResponseFactory.Create(
            year: year,
            checks: [ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: "Spring Open")]);

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}