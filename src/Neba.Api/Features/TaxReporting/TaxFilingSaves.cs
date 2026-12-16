using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFilingSaves
{
    extension(AppDbContext db)
    {
        public async Task<ErrorOr<Success>> SaveOrConflictAsync(CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);

                return Result.Success;
            }
            catch (DbUpdateConcurrencyException)
            {
                return TaxFilingRequestErrors.ConcurrentChange;
            }
            catch (UniqueConstraintException)
            {
                return TaxFilingRequestErrors.ConcurrentChange;
            }
        }
    }
}
