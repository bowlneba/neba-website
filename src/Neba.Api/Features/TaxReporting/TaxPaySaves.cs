using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxPaySaves
{
    extension(AppDbContext db)
    {
        /// <summary>A changed amount reopens a completed year. True when it did; the caller saves.</summary>
        public async Task<bool> ReopenPayYearAsync(int year, CancellationToken ct)
        {
            var completed = await db.TaxPayYears.SingleOrDefaultAsync(payYear => payYear.TaxYear == year, ct);
            if (completed is null)
            {
                return false;
            }

            db.TaxPayYears.Remove(completed);

            return true;
        }

        /// <summary>Saves, turning a stale row version or a duplicate key into <paramref name="conflict"/>.</summary>
        public async Task<ErrorOr<Success>> SavePayOrConflictAsync(Error conflict, CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);

                return Result.Success;
            }
            catch (DbUpdateConcurrencyException)
            {
                return conflict;
            }
            catch (UniqueConstraintException)
            {
                return conflict;
            }
        }
    }
}