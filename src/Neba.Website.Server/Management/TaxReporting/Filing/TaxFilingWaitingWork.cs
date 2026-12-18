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

        // Up to four lines: each form, previous year and current year.
        var keys = (
            from form in TaxFormValues.All
            from year in new[] { current.Year - 1, current.Year }
            select (Form: form, Year: year)).ToList();

        // Asked together: the counts do not depend on each other, and all share Home's one time limit.
        var answers = await Task.WhenAll(keys.Select(key => executor.ExecuteAsync(
            ApiName, "GetTaxReturnCounts",
            ct => taxReportingApi.GetTaxReturnCountsAsync(key.Year, key.Form, ct), cancellationToken)));

        List<WaitingWork> lines = [];

        foreach (var (key, counts) in keys.Zip(answers))
        {
            if (counts.IsError)
            {
                return counts.Errors;
            }

            // MISC keeps its existing wording.
            var noun = TaxFilingDisplay.IsNec(key.Form) ? "1099-NEC" : "1099";
            var text = TaxEarningsDisplay.YearText(key.Year);
            lines.Add(new(
                counts.Value.RejectedCount + counts.Value.ErrorCount + counts.Value.ChangedCount,
                noun + " return for " + text + " needs attention",
                noun + " returns for " + text + " need attention",
                TaxFilingModule.Href(key.Year, key.Form)));
        }

        IReadOnlyCollection<WaitingWork> found = lines;

        return found.ToErrorOr();
    }
}