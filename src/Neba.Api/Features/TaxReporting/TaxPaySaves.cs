using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxPaySaves
{
    extension(AppDbContext db)
    {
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
