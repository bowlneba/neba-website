using ApexCharts;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;
using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.Api.Contracts.Memberships.ListNonRenewals;
using Neba.TestFactory;
using Neba.TestFactory.Memberships;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.Bowlers.Membership;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

/// <summary>
/// Renders the membership pages against a strict IMembershipsApi. ApiExecutor turns a call with no setup into a
/// Failure, so every call a page makes has a default: 2026 (current) and 2025. Tests replace what they need.
/// </summary>
internal sealed class MembershipHost : IDisposable
{
    public const int CurrentYear = 2026;
    public const int PriorYear = 2025;

    public const string YearPicker = "select[aria-label='Membership year']";
    public const string Figure = ".figure";

    public MembershipHost()
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddApexCharts();
        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        SetupYears(Years());
        SetupCounts((_, _) => Responses.Ok(MemberCountsResponseFactory.Create()));
        SetupNonRenewals(1, NonRenewalResponseFactory.Create());
        SetupFirstSeason(_ => Responses.Ok(FirstSeasonCountsResponseFactory.Create()));
    }

    public BunitContext Ctx { get; } = new();

    public Mock<IMembershipsApi> Api { get; } = new(MockBehavior.Strict);

    public ApiResponses Responses { get; } = new();

    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    public List<(int Year, string[] Excluded)> CountCalls { get; } = [];

    public List<(int Year, int Page, int PageSize)> ListCalls { get; } = [];

    public List<int> FirstSeasonCalls { get; } = [];

    public static MembershipYearResponse[] Years()
        =>
        [
            MembershipYearResponseFactory.Create(year: CurrentYear, isCurrent: true),
            MembershipYearResponseFactory.Create(year: PriorYear, isCurrent: false)
        ];

    public void SetupYears(params MembershipYearResponse[] years)
        => SetupYearAnswers(Responses.Ok(new CollectionResponse<MembershipYearResponse> { Items = years }));

    /// <summary>The year loads return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupYearAnswers(params IApiResponse<CollectionResponse<MembershipYearResponse>>[] responses)
    {
        var queue = new Queue<IApiResponse<CollectionResponse<MembershipYearResponse>>>(responses);
        Api.Setup(x => x.ListMembershipYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupCounts(Func<int, string[], IApiResponse<MemberCountsResponse>> respond)
        => Api.Setup(x => x.GetMemberCountsAsync(
                It.IsAny<int>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<CancellationToken>()))
            .Returns((int year, IEnumerable<string>? excluded, CancellationToken _) =>
            {
                string[] codes = [.. excluded ?? []];
                CountCalls.Add((year, codes));
                return Task.FromResult(respond(year, codes));
            });

    public void SetupLists(Func<int, int, int, IApiResponse<PaginationResponse<NonRenewalResponse>>> respond)
        => Api.Setup(x => x.ListNonRenewalsAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, int page, int pageSize, CancellationToken _) =>
            {
                ListCalls.Add((year, page, pageSize));
                return Task.FromResult(respond(year, page, pageSize));
            });

    /// <summary>Every list call returns these rows on the page it asked for, out of <paramref name="totalItems"/>.</summary>
    public void SetupNonRenewals(int totalItems, params NonRenewalResponse[] rows)
        => SetupLists((_, page, pageSize) => Responses.Ok(PaginationResponseFactory.Create<NonRenewalResponse>(
            rows, totalItems: totalItems, pageNumber: page, pageSize: pageSize)));

    public void SetupFirstSeason(Func<int, IApiResponse<FirstSeasonCountsResponse>> respond)
        => Api.Setup(x => x.GetFirstSeasonCountsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) =>
            {
                FirstSeasonCalls.Add(year);
                return Task.FromResult(respond(year));
            });

    /// <summary>Renders the not renewed list at its address with <paramref name="query"/>.</summary>
    public IRenderedComponent<NotRenewedList> RenderList(string query = "")
    {
        Navigation.NavigateTo(MembershipModule.NotRenewedRoute + query);

        return Ctx.Render<NotRenewedList>();
    }

    /// <summary>Renders the dashboard at its address with <paramref name="query"/>, such as "?year=2025".</summary>
    public IRenderedComponent<MembershipDashboard> Render(string query = "")
    {
        Navigation.NavigateTo(MembershipModule.Route + query);

        return Ctx.Render<MembershipDashboard>();
    }

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}
