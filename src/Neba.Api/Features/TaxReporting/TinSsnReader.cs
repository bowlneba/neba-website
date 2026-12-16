using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The second read of <see cref="BowlerSsn"/> outside <c>BowlerSsnStore</c>: the hash that ties a check to an SSN,
/// and the ciphertext to send for a TIN check or a return.
/// </summary>
internal sealed class TinSsnReader(AppDbContext appDbContext)
{
    public async Task<IReadOnlyDictionary<BowlerId, Hashed<BowlerPii>>> ReadHashesAsync(
        IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken cancellationToken)
    {
        var rows = await appDbContext.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => bowlerIds.Contains(ssn.BowlerId))
            .Select(ssn => new { ssn.BowlerId, ssn.Ssn.Hash })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(row => row.BowlerId, row => new Hashed<BowlerPii>(row.Hash));
    }

    /// <summary>Ciphertext and hash from one row, so they cannot disagree. Null when no SSN is on file.</summary>
    public async Task<TinSsn?> ReadForSendAsync(BowlerId bowlerId, CancellationToken cancellationToken)
    {
        var row = await appDbContext.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => ssn.BowlerId == bowlerId)
            .Select(ssn => new { ssn.Ssn.Value, ssn.Ssn.Hash })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new TinSsn(new Encrypted<BowlerPii>(row.Value), new Hashed<BowlerPii>(row.Hash));
    }

    /// <summary>Ciphertext and hash for each bowler with an SSN on file, each pair from one row.</summary>
    public async Task<IReadOnlyDictionary<BowlerId, TinSsn>> ReadForSendAsync(
        IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken cancellationToken)
    {
        var rows = await appDbContext.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => bowlerIds.Contains(ssn.BowlerId))
            .Select(ssn => new { ssn.BowlerId, ssn.Ssn.Value, ssn.Ssn.Hash })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            row => row.BowlerId,
            row => new TinSsn(new Encrypted<BowlerPii>(row.Value), new Hashed<BowlerPii>(row.Hash)));
    }
}