using Microsoft.EntityFrameworkCore;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

/// <summary>
/// The only way to read or write <see cref="BowlerSsn"/>. Compares by hash and never decrypts. Each write saves on
/// its own, never with bowler changes, and records a value-free audit event.
/// </summary>
internal sealed class BowlerSsnStore(AppDbContext db, IBowlerSsnAuditLog auditLog)
{
    /// <summary>Per bowler, how <paramref name="candidates"/> compares with the stored hash. One query; no ciphertext read.</summary>
    public async Task<IReadOnlyDictionary<BowlerId, BowlerSsnMatch>> CompareAsync(
        IReadOnlyDictionary<BowlerId, Hashed<BowlerPii>> candidates, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0)
        {
            return new Dictionary<BowlerId, BowlerSsnMatch>();
        }

        var ids = candidates.Keys.ToList();

        var stored = await db.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => ids.Contains(ssn.BowlerId))
            .Select(ssn => new StoredHash(ssn.BowlerId, ssn.Ssn.Hash))
            .ToDictionaryAsync(row => row.BowlerId, row => row.Hash, ct);

        return candidates.ToDictionary(
            candidate => candidate.Key,
            candidate => Match(stored.GetValueOrDefault(candidate.Key), candidate.Value));
    }

    /// <summary>The legacy ids of the bowlers that have no stored SSN. One query; website-only bowlers are left out.</summary>
    public async Task<IReadOnlySet<int>> FindLegacyIdsWithoutSsnAsync(CancellationToken ct)
        => await db.Set<Bowler>()
            .Where(bowler => bowler.LegacyId != null
                && !db.Set<BowlerSsn>().Any(ssn => ssn.BowlerId == bowler.Id))
            .Select(bowler => bowler.LegacyId!.Value)
            .ToHashSetAsync(ct);

    private static BowlerSsnMatch Match(string? stored, Hashed<BowlerPii> candidate)
        => stored switch
        {
            null => BowlerSsnMatch.None,
            _ when string.Equals(stored, candidate.Value, StringComparison.Ordinal) => BowlerSsnMatch.Same,
            _ => BowlerSsnMatch.Different,
        };

    /// <summary>For each of <paramref name="hashes"/> already stored, the bowler that holds it. One query on the unique hash index.</summary>
    public async Task<IReadOnlyDictionary<Hashed<BowlerPii>, BowlerId>> FindHoldersAsync(
        IReadOnlyCollection<Hashed<BowlerPii>> hashes, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(hashes);

        if (hashes.Count == 0)
        {
            return new Dictionary<Hashed<BowlerPii>, BowlerId>();
        }

        var values = hashes.Select(hash => hash.Value).Distinct(StringComparer.Ordinal).ToList();

        var holders = await db.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => values.Contains(ssn.Ssn.Hash))
            .Select(ssn => new StoredHash(ssn.BowlerId, ssn.Ssn.Hash))
            .ToListAsync(ct);

        return holders.ToDictionary(row => new Hashed<BowlerPii>(row.Hash), row => row.BowlerId);
    }

    /// <summary>
    /// Adds or replaces each bowler's SSN in one save, then records one audit event per write. A primary-key or
    /// hash-index race throws (<c>UniqueConstraintException</c>) so the Hangfire retry re-reads and compares.
    /// </summary>
    public async Task UpsertAsync(
        IReadOnlyList<(BowlerId BowlerId, EncryptedValue<BowlerPii> Ssn)> writes, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(writes);

        if (writes.Count == 0)
        {
            return;
        }

        if (writes.Select(write => write.BowlerId).Distinct().Count() != writes.Count)
        {
            throw new ArgumentException("Each bowler may appear once.", nameof(writes));
        }

        EnsureNothingElsePending();

        var ids = writes.Select(write => write.BowlerId).ToList();
        var existing = await db.Set<BowlerSsn>()
            .Where(ssn => ids.Contains(ssn.BowlerId))
            .ToDictionaryAsync(ssn => ssn.BowlerId, ct);

        var changes = new List<(BowlerId BowlerId, BowlerSsnChange Change)>(writes.Count);

        foreach (var (bowlerId, ssn) in writes)
        {
            if (existing.TryGetValue(bowlerId, out var row))
            {
                row.Replace(ssn);
                changes.Add((bowlerId, BowlerSsnChange.Replaced));
            }
            else
            {
                db.Set<BowlerSsn>().Add(BowlerSsn.Create(bowlerId, ssn));
                changes.Add((bowlerId, BowlerSsnChange.Added));
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            DetachSsnEntries();
        }

        // After the save, so a failed save leaves no false record.
        foreach (var (bowlerId, change) in changes)
        {
            await auditLog.RecordWrittenAsync(bowlerId, change, ct);
        }
    }

    // The SSN never shares a save with bowler changes: a duplicate must not roll back a bowler, nor a bowler error an SSN.
    private void EnsureNothingElsePending()
    {
        var otherPending = db.ChangeTracker.Entries().Any(entry =>
            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            && entry.Entity is not (BowlerSsn or EncryptedValue<BowlerPii>));

        if (otherPending)
        {
            throw new InvalidOperationException("BowlerSsnStore saves SSNs on their own; save or clear other changes first.");
        }
    }

    private void DetachSsnEntries()
    {
        foreach (var entry in db.ChangeTracker.Entries()
                     .Where(entry => entry.Entity is BowlerSsn or EncryptedValue<BowlerPii>)
                     .ToList())
        {
            entry.State = EntityState.Detached;
        }
    }

    // Hash is internal on EncryptedValue, so the projection lands here. ToString hides the hash.
    private sealed record StoredHash(BowlerId BowlerId, string Hash)
    {
        public override string ToString() => $"StoredHash {{ BowlerId = {BowlerId} }}";
    }
}