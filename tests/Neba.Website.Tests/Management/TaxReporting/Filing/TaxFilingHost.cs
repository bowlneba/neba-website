using System.Net;
using System.Text;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

/// <summary>
/// Renders the 1099 Filing page against a strict ITaxReportingApi. The clock is January 10, 2027, so the page's
/// default year is 2026. Years and readiness have defaults; each test sets up its review.
/// </summary>
internal sealed class TaxFilingHost : IDisposable
{
    public const int Year = 2026;
    public const string Pat = "01JSTX00000000000000000001";
    public const string Lee = "01JSTX00000000000000000002";
    public const string Sam = "01JSTX00000000000000000003";
    public const string FilingId = "01JSTF00000000000000000001";

    public TaxFilingHost(bool canFile = true, bool canViewAddresses = true)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var auth = Ctx.AddAuthorization();
        auth.SetAuthorized("staff");
        List<string> policies = [];
        if (canFile) { policies.Add(Permissions.FileTaxReturns.PolicyName); }
        if (canViewAddresses) { policies.Add(Permissions.ViewBowlerAddresses.PolicyName); }
        auth.SetPolicies([.. policies]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        CookieSync.Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(Security.Object);
        Ctx.Services.AddSingleton(CookieSync.Object);
        Ctx.Services.AddSingleton(new SessionTokenCache());
        Ctx.Services.AddScoped<SessionReplacement>();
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
                    TaxYearResponseFactory.Create(year: Year - 1, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
                ],
            }));
        Api.Setup(x => x.GetTaxYearReadinessAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int year, CancellationToken _) =>
            {
                ReadinessYears.Add(year);
                return Responses.Ok(TaxYearReadinessResponseFactory.Create(year: year));
            });
    }

    public BunitContext Ctx { get; } = new();
    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);
    public Mock<ISecurityApi> Security { get; } = new(MockBehavior.Strict);
    public Mock<ISessionCookieSync> CookieSync { get; } = new(MockBehavior.Strict);
    public int FilingCalls { get; private set; }
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));
    public ApiResponses Responses { get; } = new();
    public List<int> ReviewYears { get; } = [];
    public List<string> ReviewForms { get; } = [];
    public List<int> ReadinessYears { get; } = [];
    public ToastService Toasts => Ctx.Services.GetRequiredService<ToastService>();
    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    /// <summary>The 1099-MISC review loads return <paramref name="reviews"/> in order, then repeat the last.</summary>
    public void SetupReviews(params FilingReviewResponse[] reviews)
        => SetupReviews(TaxFormValues.Misc1099, reviews);

    public void SetupReviews(string form, params FilingReviewResponse[] reviews)
        => SetupReviewAnswers(form, [.. reviews.Select(review => Responses.Ok(review))]);

    public void SetupReviewAnswers(params IApiResponse<FilingReviewResponse>[] responses)
        => SetupReviewAnswers(TaxFormValues.Misc1099, responses);

    public void SetupReviewAnswers(string form, params IApiResponse<FilingReviewResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<FilingReviewResponse>>(responses);
        Api.Setup(x => x.GetFilingReviewAsync(It.IsAny<int>(), form, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int year, string asked, CancellationToken _) =>
            {
                ReviewYears.Add(year);
                ReviewForms.Add(asked);
                return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            });
    }

    /// <summary>The polls return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupFilings(params IApiResponse<TaxFilingResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxFilingResponse>>(responses);
        Api.Setup(x => x.GetTaxFilingAsync(FilingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                FilingCalls++;
                return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            });
    }

    public void SetupCodePrompt()
    {
        Security.Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(GetTwoFactorStatusResponseFactory.Create()));
        Security.Setup(x => x.VerifyTwoFactorCodeAsync(
                It.IsAny<Neba.Api.Contracts.Security.VerifyTwoFactorCode.VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(VerifyTwoFactorCodeResponseFactory.Create()));
    }

    public static async Task<IApiResponse<T>> RecentCodeRefusalAsync<T>()
        where T : class
    {
        const string body = "{\"status\":403,\"code\":\"Security.RecentTwoFactorCodeRequired\",\"detail\":\"This action needs a recent two-factor code.\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/test");
        using var response = new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/problem+json"),
        };
        var error = await ApiException.Create(request, HttpMethod.Post, response, new RefitSettings());

        return new StubApiResponse<T> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.Forbidden, Error = error };
    }

    public IRenderedComponent<TaxFilingPage> Render(string query = "?year=2026")
    {
        Navigation.NavigateTo(TaxFilingModule.Route + query);
        return Ctx.Render<TaxFilingPage>();
    }

    public static FilingCandidateResponse Candidate(
        string bowlerId = Pat, string name = "Smith, Pat", bool needsReason = false, bool verifyFirst = false,
        string[]? blockReasons = null)
        => FilingCandidateResponseFactory.Create() with
        {
            BowlerId = bowlerId,
            BowlerName = name,
            TotalAmount = 2_500m,
            TinStatus = TinStatusValues.Verified,
            MailingCheck = needsReason ? MailingCheckValues.Unverified : MailingCheckValues.Verified,
            Delivery = DeliveryMethodValues.OnlineAccess,
            NeedsReason = needsReason,
            VerifyFirst = verifyFirst,
            BlockReasons = blockReasons ?? [],
        };

    public static LeftOutBowlerResponse LeftOut(string reason, string bowlerId = Sam, string name = "Stone, Sam")
        => LeftOutBowlerResponseFactory.Create() with
        {
            BowlerId = bowlerId,
            BowlerName = name,
            TotalAmount = 2_100m,
            LeftOutReasons = [reason],
        };

    public static FilingReturnResponse Return(
        string status, string bowlerId = Pat, string name = "Smith, Pat", string returnId = "01JSTR00000000000000000001")
        => FilingReturnResponseFactory.Create() with
        {
            ReturnId = returnId,
            BowlerId = bowlerId,
            BowlerName = name,
            Status = status,
            TotalAmount = 2_500m,
            Delivery = DeliveryMethodValues.OnlineAccess,
            OnlineAccessStatus = null,
            ConsentStatus = null,
            MailedCopyStatus = null,
            MailOrderedAtUtc = null,
            MailRequestedAtUtc = null,
            IsOutOfDate = false,
            OutOfDateReasons = [],
            CurrentTotalAmount = null,
            NeedsCorrection = false,
            CanDiscard = status == TaxReturnStatusValues.Prepared,
            CanOrderMail = false,
            ErrorCode = null,
            ErrorField = null,
        };

    public static FilingReviewResponse Review(
        FilingCandidateResponse[]? candidates = null,
        FilingCandidateResponse[]? blocked = null,
        LeftOutBowlerResponse[]? leftOut = null,
        FilingReturnResponse[]? returns = null,
        LatestFilingResponse? latest = null,
        bool isReady = true,
        bool isPrepareOpen = true,
        string form = TaxFormValues.Misc1099)
        => FilingReviewResponseFactory.Create() with
        {
            TaxYear = Year,
            Form = form,
            SendBy = new DateOnly(2027, 1, 31),
            IrsDeadline = form == TaxFormValues.Nec1099 ? new DateOnly(2027, 2, 1) : new DateOnly(2027, 3, 31),
            AutomaticMailOn = new DateOnly(2027, 1, 25),
            IsReady = isReady,
            IsPrepareOpen = isPrepareOpen,
            Candidates = candidates ?? [],
            Blocked = blocked ?? [],
            LeftOut = leftOut ?? [],
            Returns = returns ?? [],
            LatestFiling = latest,
        };

    /// <summary>A 1099-NEC candidate: all pay, no prizes. The NEC total is the pay.</summary>
    public static FilingCandidateResponse NecCandidate(string bowlerId = Pat, string name = "Smith, Pat")
        => Candidate(bowlerId, name) with { TournamentPrizeMoney = 0m, SeriesPayouts = 0m, Pay = 2_500m };

    public static FilingReturnResponse NecReturn(
        string status, string bowlerId = Pat, string name = "Smith, Pat", string returnId = "01JSTR00000000000000000001")
        => Return(status, bowlerId, name, returnId) with { Pay = 2_500m };

    public static LatestFilingResponse Latest(string kind, string state, string? failureCode = null)
        => LatestFilingResponseFactory.Create() with
        {
            FilingId = FilingId,
            Kind = kind,
            State = state,
            FailureCode = failureCode,
        };

    public static TaxFilingResponse FilingResult(string kind, string state, params string[] statuses)
        => TaxFilingResponseFactory.Create() with
        {
            FilingId = FilingId,
            Kind = kind,
            State = state,
            FailureCode = null,
            ReturnCount = statuses.Length,
            Returns = [.. statuses.Select(status => TaxFilingResultResponseFactory.Create() with { Status = status })],
        };

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}