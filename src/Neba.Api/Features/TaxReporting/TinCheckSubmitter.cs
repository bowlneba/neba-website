using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Sends one bowler's name and SSN to be checked. Pending is saved before the send, so a second request is never
/// made while one is waiting.
/// </summary>
[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class TinCheckSubmitter(
    AppDbContext db,
    TinProfiles profiles,
    TinSsnReader ssnReader,
    ITinMatcher matcher,
    IHasher<BowlerPii> hasher,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock,
    ILogger<TinCheckSubmitter> logger)
{
    public async Task<ErrorOr<TinCheckResult>> SubmitAsync(BowlerId bowlerId, CancellationToken ct)
    {
        db.ChangeTracker.Clear();

        var begun = await BeginAsync(bowlerId, ct);

        if (begun.IsError)
        {
            return begun.Errors;
        }

        // Saved as Pending: a cancelled caller must not cut the send or lose the reply.
        var (requestId, name, ssn) = begun.Value;

        // Before the send, so a check left waiting by a crash is still looked at.
        scheduler.WatchPendingChecks();
        var reply = await matcher.SubmitAsync(requestId, name, ssn, CancellationToken.None);

        return await StoreAsync(bowlerId, requestId, reply, CancellationToken.None);
    }

    private async Task<ErrorOr<(Guid RequestId, Name Name, Encrypted<BowlerPii> Ssn)>> BeginAsync(
        BowlerId bowlerId, CancellationToken ct)
    {
        using var held = await profiles.LockAsync(bowlerId, ct);

        if (held is null)
        {
            return TinProfileErrors.Busy;
        }

        var name = await db.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == bowlerId)
            .Select(bowler => bowler.Name)
            .SingleOrDefaultAsync(ct);

        if (name is null)
        {
            return TaxReportingErrors.BowlerNotFound(bowlerId);
        }

        // Ciphertext and hash come from one row, so what is sent is what the hash names.
        var ssn = await ssnReader.ReadForSendAsync(bowlerId, ct);

        if (ssn is null)
        {
            return TinProfileErrors.NoSsn;
        }

        var profile = await profiles.FindAsync(bowlerId, ct);

        if (profile is null)
        {
            profile = BowlerTaxProfile.Create(bowlerId);
            db.Add(profile);
        }

        var requestId = Guid.NewGuid();
        var begun = profile.BeginCheck(TinPairHash.Compute(hasher, name, ssn.Hash), requestId, clock.GetUtcNow());

        if (begun.IsError)
        {
            return begun.Errors;
        }

        var saved = await profiles.SaveOrConflictAsync(ct);

        return saved.IsError
            ? saved.Errors
            : (requestId, name, ssn.Encrypted);
    }

    private async Task<TinCheckResult> StoreAsync(
        BowlerId bowlerId, Guid requestId, TinSubmitResult reply, CancellationToken ct)
    {
        // If the lock cannot be had, the row version and request id still guard the write.
        using var held = await profiles.LockAsync(bowlerId, ct);
        db.ChangeTracker.Clear();

        var profile = await profiles.FindAsync(bowlerId, ct)
            ?? throw new InvalidOperationException($"TIN profile for bowler {bowlerId} is missing after a send.");
        var now = clock.GetUtcNow();

        switch (reply.Outcome)
        {
            case TinSubmitOutcome.Accepted:
                await StoreAcceptedAsync(profile, requestId, reply, now, ct);
                break;
            case TinSubmitOutcome.Rejected:
                profile.ReturnTry(requestId, TinCheckCodes.SubmissionRejected);
                break;
            case TinSubmitOutcome.NoCredit:
                profile.ReturnTry(requestId, TinCheckCodes.NoCredit);
                break;
            case TinSubmitOutcome.RateLimited:
                profile.ReturnTry(requestId, TinCheckCodes.RateLimited);
                break;
            case TinSubmitOutcome.NotPrepared:
            case TinSubmitOutcome.NotSent:
                profile.ReturnTry(requestId, TinCheckCodes.ServiceUnavailable);
                break;
            case TinSubmitOutcome.NameNotSendable:
                profile.FailWithoutSending(requestId, TinCheckCodes.NameNotSendable);
                break;
            // TaxBandits has locked the SSN (F72-100005): Failed, so staff can verify manually, with no tries.
            case TinSubmitOutcome.NoTriesLeft:
                // A profile reset during the send holds a new SSN, which this lock says nothing about.
                if (profile.FailWithoutSending(requestId, TinCheckCodes.SubmissionRejected))
                {
                    profile.CapTriesLeft(0);
                }

                break;
            case TinSubmitOutcome.Unknown:
            default:
                break; // Stays Pending; the status job settles it.
        }

        var saved = await profiles.SaveOrConflictAsync(ct);

        if (saved.IsError)
        {
            logger.LogTinReplyNotStored(bowlerId);
            db.ChangeTracker.Clear();
            var stored = await profiles.FindAsync(bowlerId, ct) ?? profile;

            return new TinCheckResult(TinSubmitOutcome.Unknown, stored.Status, stored.TriesLeft(now), stored.CanTryAgainAt(now));
        }

        return new TinCheckResult(reply.Outcome, profile.Status, profile.TriesLeft(now), profile.CanTryAgainAt(now));
    }

    private async Task StoreAcceptedAsync(
        BowlerTaxProfile profile, Guid requestId, TinSubmitResult reply, DateTimeOffset now, CancellationToken ct)
    {
        if (profile.RecordSubmission(requestId, reply.SubmissionId!, reply.RecordId!) && reply.TriesLeft is { } theirs)
        {
            profile.CapTriesLeft(theirs);
        }

        await profiles.TrackBowlerAsync(profile.BowlerId, ct);
        var current = await profiles.ReadFingerprintAsync(profile.BowlerId, ct);

        if (current is not null
            && profile.ApplyResult(requestId, current, reply.Answer, now)
            && profile.Status == TinStatus.Verified)
        {
            await profiles.TouchBowlerAsync(profile.BowlerId, ct);
        }
    }
}

internal static partial class TinCheckSubmitterLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The TaxBandits reply for bowler {BowlerId} was not stored; the status job will settle it.")]
    public static partial void LogTinReplyNotStored(this ILogger<TinCheckSubmitter> logger, BowlerId bowlerId);
}