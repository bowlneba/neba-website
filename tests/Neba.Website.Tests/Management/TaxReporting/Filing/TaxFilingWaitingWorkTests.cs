using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingWaitingWorkTests : IDisposable
{
    private readonly Mock<ITaxReportingApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly TaxFilingWaitingWork _source;

    public TaxFilingWaitingWorkTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _source = new TaxFilingWaitingWork(
            new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _responses.Dispose();

    private void SetupYears(bool anyCurrent = true)
        => _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<TaxYearResponse>
            {
                Items =
                [
                    TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
                    TaxYearResponseFactory.Create(year: 2026, isCurrent: anyCurrent),
                ],
            }));

    private void SetupCounts(int year, string form, int rejected = 0, int errors = 0, int changed = 0)
        => _api.Setup(x => x.GetTaxReturnCountsAsync(year, form, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(TaxReturnCountsResponseFactory.Create() with
            {
                RejectedCount = rejected,
                ErrorCount = errors,
                ChangedCount = changed,
            }));

    // Every year and form has an answer (zero), because the strict mock refuses an unset call whatever the loop order.
    private void SetupAllCounts()
    {
        foreach (var year in new[] { 2025, 2026 })
        {
            foreach (var form in TaxFormValues.All)
            {
                SetupCounts(year, form);
            }
        }
    }

    [Fact(DisplayName = "Home should count the previous and current year's returns, for each form, that need attention")]
    public async Task GetAsync_ShouldReturnALinePerYearAndForm()
    {
        // Arrange
        SetupYears();
        SetupCounts(2025, TaxFormValues.Misc1099, rejected: 1);
        SetupCounts(2025, TaxFormValues.Nec1099, errors: 1);
        SetupCounts(2026, TaxFormValues.Misc1099, rejected: 1, errors: 2, changed: 3);
        SetupCounts(2026, TaxFormValues.Nec1099, changed: 2);

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(TaxFilingModule.Module);
        result.Value.Select(line => (line.Count, line.Href)).ShouldBe(
        [
            (1, "/management/tax/filing?year=2025"),
            (1, "/management/tax/filing?year=2025&form=1099-nec"),
            (6, "/management/tax/filing?year=2026"),
            (2, "/management/tax/filing?year=2026&form=1099-nec"),
        ], ignoreOrder: true);
        result.Value.Single(line => line.Href == "/management/tax/filing?year=2025").Text.ShouldBe("1099 return for 2025 needs attention");
        result.Value.Single(line => line.Href.EndsWith("2026&form=1099-nec", StringComparison.Ordinal)).Text
            .ShouldBe("1099-NEC returns for 2026 need attention");
    }

    [Theory(DisplayName = "A failed count should be an error, not zero lines")]
    [InlineData(2025, TaxFormValues.Misc1099, TestDisplayName = "The first count asked")]
    [InlineData(2026, TaxFormValues.Nec1099, TestDisplayName = "The last count asked")]
    public async Task GetAsync_ShouldReturnError_WhenACountFails(int year, string form)
    {
        // Arrange
        SetupYears();
        SetupAllCounts();
        _api.Setup(x => x.GetTaxReturnCountsAsync(year, form, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<TaxReturnCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "With no current year Home should get an error and ask for no counts")]
    public async Task GetAsync_ShouldReturnError_WhenNoYearIsCurrent()
    {
        // Arrange
        SetupYears(anyCurrent: false);

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        _api.Verify(x => x.GetTaxReturnCountsAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Home should ask for every count before waiting for any answer")]
    public async Task GetAsync_ShouldAskForAllCountsTogether()
    {
        // Arrange
        SetupYears();
        var answer = new TaskCompletionSource<IApiResponse<TaxReturnCountsResponse>>();
        _api.Setup(x => x.GetTaxReturnCountsAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(answer.Task);

        // Act
        var work = _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _api.Verify(x => x.GetTaxReturnCountsAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(4));

        answer.SetResult(_responses.Ok(TaxReturnCountsResponseFactory.Create()));
        (await work).IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "A failed year list should be an error")]
    public async Task GetAsync_ShouldReturnError_WhenYearsFail()
    {
        // Arrange
        _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }
}