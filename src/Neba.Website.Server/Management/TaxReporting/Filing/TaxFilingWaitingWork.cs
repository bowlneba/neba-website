using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

internal sealed class TaxFilingWaitingWork(ApiExecutor executor, ITaxReportingApi taxReportingApi) : IWaitingWorkSource
{
    private const string ApiName = "TaxReporting";

    public ManagementModule Owner => TaxFilingModule.Module;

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

        List<WaitingWork> lines = [];

        // Up to four lines: each form, previous year and current year. MISC keeps its existing wording.
        foreach (var form in TaxFormValues.All)
        {
            var noun = TaxFilingDisplay.IsNec(form) ? "1099-NEC" : "1099";

            foreach (var year in new[] { current.Year - 1, current.Year })
            {
                var counts = await executor.ExecuteAsync(
                    ApiName, "GetTaxReturnCounts",
                    ct => taxReportingApi.GetTaxReturnCountsAsync(year, form, ct), cancellationToken);

                if (counts.IsError)
                {
                    return counts.Errors;
                }

                var text = TaxEarningsDisplay.YearText(year);
                lines.Add(new(
                    counts.Value.RejectedCount + counts.Value.ErrorCount + counts.Value.ChangedCount,
                    noun + " return for " + text + " needs attention",
                    noun + " returns for " + text + " need attention",
                    TaxFilingModule.Href(year, form)));
            }
        }

        IReadOnlyCollection<WaitingWork> found = lines;

        return found.ToErrorOr();
    }
}