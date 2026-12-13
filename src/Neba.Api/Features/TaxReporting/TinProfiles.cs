using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The lock, the load and the pair hash for a bowler's tax profile. Every writer of a profile or an SSN that could
/// race a verification takes the lock.
/// </summary>
internal sealed class TinProfiles(AppDbContext db, TinSsnReader ssnReader, IHasher<BowlerPii> hasher, IKeyedLockProvider locks)
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan JobLockWait = TimeSpan.FromSeconds(60);

    public static string LockKey(BowlerId bowlerId) => $"tin-profile:{bowlerId}";

    public Task<IDisposable?> LockAsync(BowlerId bowlerId, CancellationToken ct)
        => LockAsync(bowlerId, LockWait, ct);

    public Task<IDisposable?> LockAsync(BowlerId bowlerId, TimeSpan wait, CancellationToken ct)
        => locks.TryAcquireAsync(LockKey(bowlerId), wait, ct);

    public Task<BowlerTaxProfile?> FindAsync(BowlerId bowlerId, CancellationToken ct)
        => db.FindTaxProfileAsync(bowlerId, ct);

    /// <summary>For the sync: resets a tracked profile whose name or SSN changed. The caller saves.</summary>
    public async Task<bool> ResetIfChangedAsync(BowlerTaxProfile profile, Name name, CancellationToken ct)
    {
        if (profile.PairHash is null)
        {
            return false;
        }

        var hashes = await ssnReader.ReadHashesAsync([profile.BowlerId], ct);

        return hashes.TryGetValue(profile.BowlerId, out var ssnHash)
            && profile.ResetIfPairChanged(TinPairHash.Compute(hasher, name, ssnHash));
    }

    /// <summary>
    /// Call before reading the pair for a write that may verify: the tracked row version then predates the read,
    /// so a sync that changes the name in between makes the save fail.
    /// </summary>
    public Task TrackBowlerAsync(BowlerId bowlerId, CancellationToken ct)
        => db.Bowlers.SingleAsync(bowler => bowler.Id == bowlerId, ct);

    /// <summary>The stored name and SSN as they are now. Null when the bowler or the SSN is missing.</summary>
    public async Task<TinFingerprint?> ReadFingerprintAsync(BowlerId bowlerId, CancellationToken ct)
    {
        var name = await db.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == bowlerId)
            .Select(bowler => bowler.Name)
            .SingleOrDefaultAsync(ct);
        var hashes = await ssnReader.ReadHashesAsync([bowlerId], ct);

        return name is not null && hashes.TryGetValue(bowlerId, out var ssnHash)
            ? TinPairHash.Compute(hasher, name, ssnHash)
            : null;
    }

    /// <summary>Moves the bowler's row version on the next save, so a sync already in flight fails and retries.</summary>
    public async Task TouchBowlerAsync(BowlerId bowlerId, CancellationToken ct)
    {
        var bowler = await db.Bowlers.SingleAsync(candidate => candidate.Id == bowlerId, ct);
        db.Entry(bowler).State = EntityState.Modified;
    }

    public async Task<ErrorOr<Success>> SaveOrConflictAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);

            return Result.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return TinProfileErrors.ConcurrentChange;
        }
        catch (UniqueConstraintException)
        {
            return TinProfileErrors.ConcurrentChange;
        }
    }
}
