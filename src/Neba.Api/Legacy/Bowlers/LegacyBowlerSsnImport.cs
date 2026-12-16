using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Imports bowlers' SSNs from the Software. Compares by hash and encrypts only a new or changed value, so a rerun
/// makes about no Key Vault calls. A blank Software value never removes the website's. Plaintext lives only inside
/// <c>HashLegacyValue</c> and <c>EncryptLegacyValueAsync</c>.
/// </summary>
[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class LegacyBowlerSsnImport(
    AppDbContext db,
    BowlerSsnStore store,
    LegacyDecryptor decryptor,
    IHasher<BowlerPii> hasher,
    IEncryptor<BowlerPii> encryptor,
    ILogger<LegacyBowlerSsnImport> logger,
    TinProfiles tinProfiles,
    TimeProvider clock)
{
    // How many rows one round of reads covers. Each SSN is then saved on its own, under the bowler's lock.
    internal const int SaveBatchSize = 50;

    /// <summary>
    /// Imports <paramref name="rows"/>, encrypting and saving each new or changed value. An SSN the website owns is
    /// kept, and the difference recorded.
    /// </summary>
    public Task<LegacyBowlerSsnImportResult> ImportAsync(IReadOnlyList<LegacyBowlerSsnRow> rows, CancellationToken ct)
        => RunAsync(rows, ImportMode.Write, ct);

    /// <summary>
    /// Reads, decrypts, checks and compares <paramref name="rows"/>, but encrypts and saves nothing. The Added and
    /// Replaced counts are what <see cref="ImportAsync"/> would write.
    /// </summary>
    public Task<LegacyBowlerSsnImportResult> PreviewAsync(IReadOnlyList<LegacyBowlerSsnRow> rows, CancellationToken ct)
        => RunAsync(rows, ImportMode.DryRun, ct);

    private enum ImportMode
    {
        Write,
        DryRun
    }

    private async Task<LegacyBowlerSsnImportResult> RunAsync(
        IReadOnlyList<LegacyBowlerSsnRow> rows, ImportMode mode, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var tally = new Tally();
        var present = rows.Where(row => !string.IsNullOrWhiteSpace(row.Ssn)).ToList();
        tally.Blank = rows.Count - present.Count;

        // Hashes for the whole call before any write, so a duplicate is found however the rows are ordered or chunked.
        var hashed = await HashAllAsync(present, tally, ct);
        var sharedHashes = hashed
            .GroupBy(row => row.Hash)
            .Where(group => group.Count() > 1)
            .ToDictionary(group => group.Key, group => group.Select(row => row.Row.Id).ToList());

        foreach (var chunk in hashed.Chunk(SaveBatchSize))
        {
            await ImportChunkAsync(chunk, sharedHashes, mode, tally, ct);
        }

        var result = tally.ToResult(mode, rows.Count);

        if (result.DryRun)
        {
            logger.LogSsnDryRunCompleted(
                result.Read, result.Blank, result.Unchanged, result.Added, result.Replaced, result.Kept, result.ProblemCount);
        }
        else
        {
            logger.LogSsnImportCompleted(
                result.Read, result.Blank, result.Unchanged, result.Added, result.Replaced, result.Kept, result.ProblemCount);
        }

        return result;
    }

    private async Task<List<HashedRow>> HashAllAsync(List<LegacyBowlerSsnRow> rows, Tally tally, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var legacyIds = rows.ConvertAll(row => (int?)row.Id);
        var bowlerIds = await db.Set<Bowler>()
            .Where(bowler => legacyIds.Contains(bowler.LegacyId))
            .Select(bowler => new { bowler.LegacyId, bowler.Id })
            .ToDictionaryAsync(bowler => bowler.LegacyId!.Value, bowler => bowler.Id, ct);

        List<HashedRow> hashed = [with(rows.Count)];

        foreach (var row in rows)
        {
            // Checked first, so a row the website cannot hold is never decrypted.
            if (!bowlerIds.TryGetValue(row.Id, out var bowlerId))
            {
                logger.LogSsnNoWebsiteBowler(row.Id);
                tally.Report(LegacyBowlerSsnProblem.NoWebsiteBowler, row.Id);
                continue;
            }

            var (hash, problem) = HashLegacyValue(row);

            if (hash is null)
            {
                tally.Report(problem!.Value, row.Id);
                continue;
            }

            hashed.Add(new HashedRow(row, bowlerId, hash));
        }

        return hashed;
    }

    private async Task ImportChunkAsync(
        HashedRow[] chunk,
        Dictionary<Hashed<BowlerPii>, List<int>> sharedHashes,
        ImportMode mode,
        Tally tally,
        CancellationToken ct)
    {
        var matches = await store.CompareAsync(chunk.ToDictionary(row => row.BowlerId, row => row.Hash), ct);
        var holders = await store.FindHoldersAsync([.. chunk.Select(row => row.Hash).Distinct()], ct);
        var holderLegacyIds = await LegacyIdsOfAsync([.. holders.Values.Distinct()], ct);

        var websiteOwned = await db.FindWebsiteOwnedAsync([.. chunk.Select(row => row.BowlerId)], ct);

        var profileSsnHashes = await db.FindTaxProfileSsnHashesAsync([.. chunk.Select(row => row.BowlerId)], ct);

        // The SSN is saved before its profile is reset, so a run that stopped in between left these behind.
        var staleProfiles = chunk
            .Where(row => profileSsnHashes.TryGetValue(row.BowlerId, out var hash) && hash != row.Hash.Value)
            .Select(row => row.BowlerId)
            .ToHashSet();

        foreach (var row in chunk)
        {
            var match = matches[row.BowlerId];
            var owned = websiteOwned.Contains(row.BowlerId);

            if (match == BowlerSsnMatch.Same)
            {
                tally.Unchanged++;

                if (mode == ImportMode.Write)
                {
                    await SettleUnchangedAsync(row.BowlerId, owned, staleProfiles.Contains(row.BowlerId), ct);
                }
            }
            else if (owned)
            {
                // Before the duplicate checks: nothing will be written for this bowler.
                tally.Kept++;

                if (mode == ImportMode.Write)
                {
                    await RecordSsnDifferenceAsync(row.BowlerId, ct);
                }
            }
            // The bowler that already holds the hash keeps it.
            else if (holders.TryGetValue(row.Hash, out var holder) && holder != row.BowlerId)
            {
                ReportDuplicate(row.Row.Id, holderLegacyIds.GetValueOrDefault(holder), tally);
            }
            // No bowler holds it yet, so none of them gets it: the result must not depend on row order.
            else if (sharedHashes.TryGetValue(row.Hash, out var sharers))
            {
                ReportDuplicate(row.Row.Id, sharers.First(id => id != row.Row.Id), tally);
            }
            else
            {
                await SaveNewOrChangedAsync(row, match, mode, tally, ct);
            }
        }
    }

    // The SSN already matches: only the profile may need tidying.
    private Task SettleUnchangedAsync(BowlerId bowlerId, bool owned, bool stale, CancellationToken ct)
    {
        return (owned, stale) switch
        {
            (true, _) => ClearSsnDifferenceAsync(bowlerId, ct),
            (false, true) => ResetStaleProfileAsync(bowlerId, ct),
            _ => Task.CompletedTask,
        };
    }

    private async Task SaveNewOrChangedAsync(
        HashedRow row, BowlerSsnMatch match, ImportMode mode, Tally tally, CancellationToken ct)
    {
        // Encrypted outside the lock: it calls Key Vault.
        var written = mode == ImportMode.DryRun
            || await WriteAsync(row.BowlerId, await EncryptLegacyValueAsync(row.Row, ct), ct);

        if (!written)
        {
            tally.Kept++;
        }
        else if (match == BowlerSsnMatch.None)
        {
            tally.Added++;
        }
        else
        {
            tally.Replaced++;
        }
    }

    // Checks ownership and writes under the lock. False when the website has come to own the SSN.
    private async Task<bool> WriteAsync(BowlerId bowlerId, EncryptedValue<BowlerPii> ssn, CancellationToken ct)
    {
        using var held = await tinProfiles.LockAsync(bowlerId, TinProfiles.JobLockWait, ct)
            ?? throw new TimeoutException($"Tax profile lock not acquired for bowler {bowlerId}.");

        db.ChangeTracker.Clear();
        var profile = await db.FindTaxProfileAsync(bowlerId, ct);

        if (profile?.Owner == NameOwner.Website)
        {
            profile.RecordDifference(OwnedField.Ssn, clock.GetUtcNow());
            await db.SaveChangesAsync(ct);

            return false;
        }

        // Its own save. The profile is loaded but unchanged, so the store finds nothing else pending.
        await store.UpsertAsync([(bowlerId, ssn)], ct);

        if (profile is not null)
        {
            await ResetIfChangedAsync(profile, ct);
        }

        return true;
    }

    private async Task ResetStaleProfileAsync(BowlerId bowlerId, CancellationToken ct)
    {
        using var held = await tinProfiles.LockAsync(bowlerId, TinProfiles.JobLockWait, ct)
            ?? throw new TimeoutException($"Tax profile lock not acquired for bowler {bowlerId}.");

        db.ChangeTracker.Clear();

        if (await db.FindTaxProfileAsync(bowlerId, ct) is { } profile)
        {
            await ResetIfChangedAsync(profile, ct);
        }
    }

    private async Task ResetIfChangedAsync(BowlerTaxProfile profile, CancellationToken ct)
    {
        var name = await db.Set<Bowler>().AsNoTracking()
            .Where(bowler => bowler.Id == profile.BowlerId)
            .Select(bowler => bowler.Name)
            .SingleAsync(ct);

        if (await tinProfiles.ResetIfChangedAsync(profile, name, ct))
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private Task RecordSsnDifferenceAsync(BowlerId bowlerId, CancellationToken ct)
        => ChangeWebsiteOwnedAsync(bowlerId, profile => profile.RecordDifference(OwnedField.Ssn, clock.GetUtcNow()), ct);

    private Task ClearSsnDifferenceAsync(BowlerId bowlerId, CancellationToken ct)
        => ChangeWebsiteOwnedAsync(bowlerId, profile => profile.ClearDifference(OwnedField.Ssn), ct);

    // Under the lock: a difference row does not move the profile's row version, so a return to the Software saved
    // in between would not be seen.
    private async Task ChangeWebsiteOwnedAsync(BowlerId bowlerId, Func<BowlerTaxProfile, bool> change, CancellationToken ct)
    {
        using var held = await tinProfiles.LockAsync(bowlerId, TinProfiles.JobLockWait, ct)
            ?? throw new TimeoutException($"Tax profile lock not acquired for bowler {bowlerId}.");

        db.ChangeTracker.Clear();
        var profile = await db.FindTaxProfileAsync(bowlerId, ct);

        if (profile?.Owner == NameOwner.Website && change(profile))
        {
            await db.SaveChangesAsync(ct);
        }
    }

    // Decrypt, normalize, hash. The plaintext is a local here and goes nowhere else.
    private (Hashed<BowlerPii>? Hash, LegacyBowlerSsnProblem? Problem) HashLegacyValue(LegacyBowlerSsnRow row)
    {
        string plaintext;

        try
        {
            plaintext = decryptor.Decrypt(row.Ssn!);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            // Logged by type only, never the exception object: its message or stack can quote the input, and
            // HangfireConsoleLoggerProvider writes whole exceptions to the dashboard.
            logger.LogSsnUndecryptable(row.Id, exception.GetType().Name);

            return (null, LegacyBowlerSsnProblem.Undecryptable);
        }

        if (!SsnFormat.TryNormalize(plaintext, out var digits))
        {
            logger.LogSsnNotNineDigits(row.Id);

            return (null, LegacyBowlerSsnProblem.NotNineDigits);
        }

        return (hasher.Hash(digits), null);
    }

    // Decrypted a second time on purpose, so no plaintext is held across the database round trips above. One Key
    // Vault wrap call per value.
    private async Task<EncryptedValue<BowlerPii>> EncryptLegacyValueAsync(LegacyBowlerSsnRow row, CancellationToken ct)
    {
        if (!SsnFormat.TryNormalize(decryptor.Decrypt(row.Ssn!), out var digits))
        {
            // It read the first time, so this is a bug, not bad data. The message names the bowler only.
            throw new InvalidOperationException($"Legacy bowler {row.Id}'s SSN read differently the second time.");
        }

        var encrypted = await encryptor.EncryptAsync(digits, ct);

        return new EncryptedValue<BowlerPii>(encrypted, hasher.Hash(digits));
    }

    private async Task<Dictionary<BowlerId, int?>> LegacyIdsOfAsync(List<BowlerId> bowlerIds, CancellationToken ct)
        => bowlerIds.Count == 0
            ? []
            : await db.Set<Bowler>()
                .Where(bowler => bowlerIds.Contains(bowler.Id))
                .Select(bowler => new { bowler.Id, bowler.LegacyId })
                .ToDictionaryAsync(bowler => bowler.Id, bowler => bowler.LegacyId, ct);

    private void ReportDuplicate(int legacyBowlerId, int? holderLegacyBowlerId, Tally tally)
    {
        logger.LogSsnDuplicate(legacyBowlerId, holderLegacyBowlerId);
        tally.Report(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler, legacyBowlerId);
        tally.Duplicates.Add(new LegacyBowlerSsnDuplicate(legacyBowlerId, holderLegacyBowlerId));
    }

    private sealed record HashedRow(LegacyBowlerSsnRow Row, BowlerId BowlerId, Hashed<BowlerPii> Hash);

    private sealed class Tally
    {
        private readonly Dictionary<LegacyBowlerSsnProblem, List<int>> _problems = [];

        public int Blank { get; set; }

        public int Unchanged { get; set; }

        public int Added { get; set; }

        public int Replaced { get; set; }

        public int Kept { get; set; }

        public List<LegacyBowlerSsnDuplicate> Duplicates { get; } = [];

        public void Report(LegacyBowlerSsnProblem problem, int legacyBowlerId)
        {
            if (!_problems.TryGetValue(problem, out var ids))
            {
                ids = [];
                _problems[problem] = ids;
            }

            ids.Add(legacyBowlerId);
        }

        public LegacyBowlerSsnImportResult ToResult(ImportMode mode, int read)
            => new(
                mode == ImportMode.DryRun, read, Blank, Unchanged, Added, Replaced,
                _problems.ToDictionary(
                    pair => pair.Key,
                    pair => (IReadOnlyList<int>)[.. pair.Value.Distinct().Order()]),
                [.. Duplicates.OrderBy(duplicate => duplicate.LegacyBowlerId)])
            {
                Kept = Kept,
            };
    }
}

/// <summary>Why a legacy SSN was not stored. The website keeps what it had.</summary>
internal enum LegacyBowlerSsnProblem
{
    Undecryptable,
    NotNineDigits,
    DuplicateOfAnotherBowler,
    NoWebsiteBowler
}

/// <summary>A legacy bowler whose SSN matches another bowler's. The holder's legacy id is null for a website-only bowler.</summary>
internal sealed record LegacyBowlerSsnDuplicate(int LegacyBowlerId, int? HolderLegacyBowlerId);

/// <summary>
/// What an import did. In a dry run, <see cref="Added"/> and <see cref="Replaced"/> are what a real run would write.
/// Holds legacy ids and counts only.
/// </summary>
internal sealed record LegacyBowlerSsnImportResult(
    bool DryRun,
    int Read,
    int Blank,
    int Unchanged,
    int Added,
    int Replaced,
    IReadOnlyDictionary<LegacyBowlerSsnProblem, IReadOnlyList<int>> Problems,
    IReadOnlyList<LegacyBowlerSsnDuplicate> Duplicates)
{
    /// <summary>SSNs the Software differs on that the website owns, so left alone.</summary>
    public int Kept { get; init; }

    public int ProblemCount => Problems.Values.Sum(ids => ids.Count);

    public bool HasProblems => ProblemCount > 0;
}

internal static partial class LegacyBowlerSsnImportLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId}'s SSN could not be decrypted ({ExceptionType}); the website kept what it had.")]
    public static partial void LogSsnUndecryptable(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId, string exceptionType);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId}'s SSN is not nine digits; the website kept what it had.")]
    public static partial void LogSsnNotNineDigits(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId}'s SSN matches another bowler's (legacy id {HolderLegacyBowlerId}; blank for a website-only bowler); not saved.")]
    public static partial void LogSsnDuplicate(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId, int? holderLegacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} has an SSN in the Software but no website record; not saved.")]
    public static partial void LogSsnNoWebsiteBowler(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId);

    [SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
        Justification = "One parameter for each value in the log message.")]
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN dry run finished: {Read} read, {Blank} blank, {Unchanged} already current, {Added} would add, {Replaced} would replace, {Kept} website-owned kept, {Problems} with problems.")]
    public static partial void LogSsnDryRunCompleted(this ILogger<LegacyBowlerSsnImport> logger, int read, int blank, int unchanged, int added, int replaced, int kept, int problems);

    [SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
        Justification = "One parameter for each value in the log message.")]
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN import finished: {Read} read, {Blank} blank, {Unchanged} already current, {Added} added, {Replaced} replaced, {Kept} website-owned kept, {Problems} with problems.")]
    public static partial void LogSsnImportCompleted(this ILogger<LegacyBowlerSsnImport> logger, int read, int blank, int unchanged, int added, int replaced, int kept, int problems);
}