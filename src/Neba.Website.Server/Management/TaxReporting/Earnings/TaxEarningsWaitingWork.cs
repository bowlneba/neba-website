using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

internal sealed class TaxEarningsWaitingWork(ApiExecutor executor, ITaxReportingApi taxReportingApi) : IWaitingWorkSource
{
    private const string ApiName = "TaxReporting";

    public ManagementModule Owner => TaxEarningsModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        // The API owns the Eastern-time rule for which year is current.
        var years = await executor.ExecuteAsync(ApiName, "ListTaxYears", taxReportingApi.ListTaxYearsAsync, cancellationToken);

        if (years.IsError)
        {
            return years.Errors;
        }

        if (years.Value.Items.FirstOrDefault(year => year.IsCurrent) is not { } current)
        {
            return Error.Failure("TaxReporting.NoCurrentYear", "The API listed no current tax year.");
        }

        var counts = await executor.ExecuteAsync(
            ApiName, "GetYearlyEarningsCounts",
            ct => taxReportingApi.GetYearlyEarningsCountsAsync(current.Year, ct), cancellationToken);

        if (counts.IsError)
        {
            return counts.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(counts.Value.AtOrOverWithoutSsnCount,
                "bowler at or over the 1099 threshold has no SSN on file",
                "bowlers at or over the 1099 threshold have no SSN on file",
                TaxEarningsModule.Href(current.Year, YearlyEarningsFilterValues.AtOrOverNoSsn)),
        ];

        return lines.ToErrorOr();
    }
}
