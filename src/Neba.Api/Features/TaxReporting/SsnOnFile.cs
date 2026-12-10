using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The one read of <see cref="BowlerSsn"/> outside <c>BowlerSsnStore</c>: which bowlers have an SSN on file.
/// Exposes ids only, never ciphertext or hash. Allowed by BowlerSsnAccessTests.
/// </summary>
internal sealed class SsnOnFile(AppDbContext appDbContext)
{
    /// <summary>Bowlers with a <c>bowler_ssns</c> row. Compose into a query on the same context; selects bowler_id only.</summary>
    public IQueryable<BowlerId> BowlerIds
        => appDbContext.Set<BowlerSsn>()
            .Select(bowlerSsn => bowlerSsn.BowlerId);
}
