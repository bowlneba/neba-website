using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfileCounts;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxEarningsWaitingWorkTests : IDisposable
{
    private const int CurrentYear = 2026;

    private readonly Mock<ITaxReportingApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly TaxEarningsWaitingWork _source;

    public TaxEarningsWaitingWorkTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        SetupDiffers(_responses.Ok(TaxProfileCountsResponseFactory.Create(differsFromSoftwareCount: 2)));

        _source = new TaxEarningsWaitingWork(
            new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _responses.Dispose();

    // 2027 is listed first, so a source that took the newest year instead of IsCurrent would ask for the wrong one.
    private static CollectionResponse<TaxYearResponse> YearsWithCurrent2026() => new()
    {
        Items =
        [
            TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
            TaxYearResponseFactory.Create(year: CurrentYear, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2025, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
        ]
    };

    private void SetupYears(IApiResponse<CollectionResponse<TaxYearResponse>> response)
        => _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

    private void SetupCounts(IApiResponse<YearlyEarningsCountsResponse> response)
        => _api.Setup(x => x.GetYearlyEarningsCountsAsync(CurrentYear, It.IsAny<CancellationToken>())).ReturnsAsync(response);

    private void SetupDiffers(IApiResponse<TaxProfileCountsResponse> response)
        => _api.Setup(x => x.GetTaxProfileCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

    [Theory(DisplayName = "Home's second line should count the bowlers who differ from the Software, and link to them")]
    [InlineData(1, "bowler differs from the Software", TestDisplayName = "One")]
    [InlineData(4, "bowlers differ from the Software", TestDisplayName = "Several")]
    public async Task GetAsync_ShouldReturnDiffersLine(int count, string text)
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear)));
        SetupDiffers(_responses.Ok(TaxProfileCountsResponseFactory.Create(differsFromSoftwareCount: count)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        var line = result.Value.ElementAt(1);
        line.Count.ShouldBe(count);
        line.Text.ShouldBe(text);
        line.Href.ShouldBe("/management/tax/earnings?year=2026&filter=differs");
    }

    [Fact(DisplayName = "A failed difference count should be an error")]
    public async Task GetAsync_ShouldReturnError_WhenDiffersCountFails()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear)));
        SetupDiffers(_responses.Failed<TaxProfileCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "Home should count the year the API marks current, not the newest listed")]
    public async Task GetAsync_ShouldCountCurrentYear_WhenAnotherYearIsNewest()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear, atOrOverWithoutSsnCount: 3)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(TaxEarningsModule.Module);
        result.IsError.ShouldBeFalse();
        result.Value.First().Count.ShouldBe(3);
    }

    [Theory(DisplayName = "Home's line should count the bowlers at or over the threshold with no SSN, in singular or plural")]
    [InlineData(1, "bowler at or over the 1099 threshold has no SSN on file", TestDisplayName = "One")]
    [InlineData(4, "bowlers at or over the 1099 threshold have no SSN on file", TestDisplayName = "Several")]
    [InlineData(0, "bowlers at or over the 1099 threshold have no SSN on file", TestDisplayName = "None, a line Home drops")]
    public async Task GetAsync_ShouldReturnNoSsnLine_WhenCountsLoad(int withoutSsn, string text)
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear, atOrOverWithoutSsnCount: withoutSsn)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        var line = result.Value.First();
        line.Count.ShouldBe(withoutSsn);
        line.Text.ShouldBe(text);
    }

    [Fact(DisplayName = "Home's line should link to the current year's at-or-over, no-SSN list")]
    public async Task GetAsync_ShouldLinkToNoSsnFilter_WhenCountsLoad()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.Value.First().Href.ShouldBe("/management/tax/earnings?year=2026&filter=atOrOverNoSsn");
    }

    [Fact(DisplayName = "A failed year list should be an error, and the counts should never be asked")]
    public async Task GetAsync_ShouldReturnError_WhenYearsFail()
    {
        // Arrange
        SetupYears(_responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        _api.Verify(x => x.GetYearlyEarningsCountsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A failed count should be an error, not zero lines")]
    public async Task GetAsync_ShouldReturnError_WhenCountsFail()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Failed<YearlyEarningsCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Theory(DisplayName = "With no current year Home should get an error, and the counts should never be asked")]
    [InlineData(0, TestDisplayName = "No years")]
    [InlineData(3, TestDisplayName = "Years, none current")]
    public async Task GetAsync_ShouldReturnError_WhenNoYearIsCurrent(int yearCount)
    {
        // Arrange
        SetupYears(_responses.Ok(new CollectionResponse<TaxYearResponse>
        {
            Items = [.. Enumerable.Range(0, yearCount)
                .Select(i => TaxYearResponseFactory.Create(year: CurrentYear - i, isCurrent: false))]
        }));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        _api.Verify(x => x.GetYearlyEarningsCountsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Home's cancellation should reach both calls")]
    public async Task GetAsync_ShouldPassCancellation_WhenCalled()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var years = _responses.Ok(YearsWithCurrent2026());
        var counts = _responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear));
        CancellationToken yearsToken = default;
        CancellationToken countsToken = default;
        _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .Callback<CancellationToken>(token => yearsToken = token)
            .ReturnsAsync(years);
        _api.Setup(x => x.GetYearlyEarningsCountsAsync(CurrentYear, It.IsAny<CancellationToken>()))
            .Callback<int, CancellationToken>((_, token) => countsToken = token)
            .ReturnsAsync(counts);

        // Act
        await _source.GetAsync(source.Token);
        await source.CancelAsync();

        // Assert
        yearsToken.IsCancellationRequested.ShouldBeTrue();
        countsToken.IsCancellationRequested.ShouldBeTrue();
    }
}