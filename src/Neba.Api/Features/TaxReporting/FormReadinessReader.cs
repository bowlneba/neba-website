using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Whether a form can be prepared and filed for a year. MISC: the year's readiness checks. NEC: pay is marked complete.</summary>
internal sealed class FormReadinessReader(AppDbContext appDbContext, TaxYearReadinessReader prizeReadiness)
{
    public async Task<bool> IsReadyAsync(TaxForm form, int year, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);

        if (form == TaxForm.Misc1099)
        {
            return (await prizeReadiness.ReadAsync(year, cancellationToken)).IsReady;
        }

        if (form == TaxForm.Nec1099)
        {
            // A row means complete. Any add, remove or changed amount deletes it.
            return await appDbContext.Set<TaxPayYear>().AsNoTracking()
                .AnyAsync(payYear => payYear.TaxYear == year, cancellationToken);
        }

        // A new form needs its own readiness rule; never default to ready.
        throw new ArgumentOutOfRangeException(nameof(form), form.Name, "No readiness rule for this form.");
    }
}
