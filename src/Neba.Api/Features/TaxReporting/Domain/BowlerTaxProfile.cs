using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// Where a bowler's name and SSN stand with the IRS check, and who owns them. A bowler with no profile is
/// Unverified and owned by the software.
/// </summary>
internal sealed class BowlerTaxProfile
    : AggregateRoot
{
    public const int MaxTries = TinTries.Max;

    public const string SystemActorId = "tin-matching";

    public const string SystemActorName = "TaxBandits";

    public static readonly TimeSpan RetryWait = TimeSpan.FromHours(96);

    private readonly List<BowlerTaxHistoryEntry> _history = [];

    private readonly List<BowlerTaxDifference> _differences = [];

    private BowlerTaxProfile()
    {
    }

    public BowlerId BowlerId { get; private init; }

    public NameOwner Owner { get; private set; } = NameOwner.Software;

    public TinStatus Status { get; private set; } = TinStatus.Unverified;

    /// <summary>True when the pair being checked had already failed, so returning its try restores Failed.</summary>
    public bool FailedBeforeCheck { get; private set; }

    /// <summary>True when the Software no longer changes the legal name.</summary>
    public bool HoldsName => Owner != NameOwner.Software;

    /// <summary>True when the IRS or staff have agreed to the pair, so undoing that needs a recent two-factor code.</summary>
    public bool IsVerified => Status == TinStatus.Verified || Status == TinStatus.ManuallyVerified;

    /// <summary>Hash of the legal name and SSN that the status belongs to.</summary>
    [PrivateData]
    public string? PairHash { get; private set; }

    /// <summary>Hash of the SSN that the tries belong to. TaxBandits counts them by SSN, whatever the name.</summary>
    [PrivateData]
    public string? SsnHash { get; private set; }

    public short AttemptsUsed { get; private set; }

    public DateTimeOffset? LastAttemptAtUtc { get; private set; }

    public Guid? RequestId { get; private set; }

    public string? SubmissionId { get; private set; }

    public string? RecordId { get; private set; }

    public string? LastErrorCode { get; private set; }

    public DateTimeOffset? VerifiedAtUtc { get; private set; }

    public string? VerifiedBy { get; private set; }

    [PersonalData]
    public string? VerifiedByName { get; private set; }

    public string? VerificationReason { get; private set; }

    /// <summary>The row version used to refuse a save based on an old read. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    public IReadOnlyCollection<BowlerTaxHistoryEntry> History => _history;

    public IReadOnlyCollection<BowlerTaxDifference> Differences => _differences;

    public static BowlerTaxProfile Create(BowlerId bowlerId) => new() { BowlerId = bowlerId };

    public int TriesLeft(DateTimeOffset now)
    {
        if (AttemptsUsed < MaxTries)
        {
            return MaxTries - AttemptsUsed;
        }

        var waitIsOver = LastAttemptAtUtc is null || now >= LastAttemptAtUtc.Value + RetryWait;

        return waitIsOver ? 1 : 0;
    }

    public DateTimeOffset? CanTryAgainAt(DateTimeOffset now)
        => TriesLeft(now) == 0 ? LastAttemptAtUtc + RetryWait : null;

    public ErrorOr<Success> BeginCheck(TinFingerprint fingerprint, Guid requestId, DateTimeOffset now)
    {
        // A new name or SSN makes the status stale, even while an older request is out.
        ResetIfPairChanged(fingerprint);

        if (Status == TinStatus.Pending)
        {
            return TinProfileErrors.CheckPending;
        }

        if (Status == TinStatus.Verified || Status == TinStatus.ManuallyVerified)
        {
            return TinProfileErrors.AlreadyVerified;
        }

        if (TriesLeft(now) == 0)
        {
            return TinProfileErrors.NoTriesLeft(CanTryAgainAt(now)!.Value);
        }

        PairHash = fingerprint.PairHash;
        SsnHash = fingerprint.SsnHash;
        AttemptsUsed = (short)Math.Min(MaxTries, AttemptsUsed + 1);
        LastAttemptAtUtc = now;
        FailedBeforeCheck = Status == TinStatus.Failed;
        Status = TinStatus.Pending;
        ClearRequest();
        RequestId = requestId;
        LastErrorCode = null;

        return Result.Success;
    }

    public bool RecordSubmission(Guid requestId, string submissionId, string recordId)
    {
        if (!IsAwaiting(requestId))
        {
            return false;
        }

        SubmissionId = submissionId;
        RecordId = recordId;

        return true;
    }

    /// <summary>TaxBandits' count wins only when it is lower than ours.</summary>
    public void CapTriesLeft(int theirs)
        => AttemptsUsed = (short)Math.Max(AttemptsUsed, MaxTries - Math.Clamp(theirs, 0, MaxTries));

    /// <summary>False when the answer is stale or says nothing new.</summary>
    public bool ApplyResult(Guid requestId, TinFingerprint current, TinAnswer answer, DateTimeOffset now)
    {
        if (!IsAwaiting(requestId) || ResetIfPairChanged(current))
        {
            return false;
        }

        switch (answer)
        {
            case TinAnswer.Matched:
                Status = TinStatus.Verified;
                Owner = NameOwner.Website;
                VerifiedAtUtc = now;
                VerifiedBy = SystemActorId;
                VerifiedByName = SystemActorName;
                VerificationReason = null;
                LastErrorCode = null;

                // Only a failed check uses a try.
                AttemptsUsed = (short)Math.Max(0, AttemptsUsed - 1);
                return true;
            case TinAnswer.NotMatched:
                Status = TinStatus.Failed;
                LastErrorCode = null;
                return true;
            case TinAnswer.Canceled:
                return ReturnTry(requestId, TinCheckCodes.Canceled);
            case TinAnswer.Pending:
            case TinAnswer.Unrecognized:
            default:
                return false;
        }
    }

    public bool ReturnTry(Guid requestId, string errorCode)
    {
        if (!IsAwaiting(requestId))
        {
            return false;
        }

        // A check that never happened says nothing new about a pair the IRS has already refused.
        GiveBack(FailedBeforeCheck ? TinStatus.Failed : TinStatus.Unverified, errorCode);

        return true;
    }

    public bool FailWithoutSending(Guid requestId, string errorCode)
    {
        if (!IsAwaiting(requestId))
        {
            return false;
        }

        GiveBack(TinStatus.Failed, errorCode);

        return true;
    }

    /// <summary>True the first time only, so each request alerts once.</summary>
    public bool FlagPending(string code)
    {
        if (Status != TinStatus.Pending || LastErrorCode is not null)
        {
            return false;
        }

        LastErrorCode = code;

        return true;
    }

    public bool ResetIfPairChanged(TinFingerprint current)
    {
        if (PairHash is null || string.Equals(PairHash, current.PairHash, StringComparison.Ordinal))
        {
            return false;
        }

        Reset(current);

        return true;
    }

    public ErrorOr<Success> VerifyManually(
        TinFingerprint current, string reason, string actorId, string actorName, DateTimeOffset now)
    {
        if (Status != TinStatus.Failed || !string.Equals(PairHash, current.PairHash, StringComparison.Ordinal))
        {
            return TinProfileErrors.NotFailed;
        }

        var entry = BowlerTaxHistoryEntry.Create(BowlerId, TaxProfileAction.ManuallyVerified, reason, actorId, actorName, now);

        if (entry.IsError)
        {
            return entry.Errors;
        }

        _history.Add(entry.Value);
        Status = TinStatus.ManuallyVerified;
        Owner = NameOwner.Website;
        VerifiedAtUtc = now;
        VerifiedBy = actorId;
        VerifiedByName = actorName;
        VerificationReason = entry.Value.Reason;
        LastErrorCode = null;

        return Result.Success;
    }

    /// <summary>
    /// Records a staff name edit. A new legal name is held by the website from now on, so the Software sync cannot
    /// undo it before it is checked; the SSN still follows the Software until verified. A nickname alone holds nothing.
    /// </summary>
    public ErrorOr<Success> ChangeName(
        TinFingerprint changed, bool legalNameChanged, string reason, string actorId, string actorName, DateTimeOffset now)
    {
        if (Status == TinStatus.Pending)
        {
            return TinProfileErrors.CheckPending;
        }

        var action = legalNameChanged ? TaxProfileAction.LegalNameChanged : TaxProfileAction.NicknameChanged;
        var entry = BowlerTaxHistoryEntry.Create(BowlerId, action, reason, actorId, actorName, now);

        if (entry.IsError)
        {
            return entry.Errors;
        }

        _history.Add(entry.Value);

        if (!legalNameChanged)
        {
            return Result.Success;
        }

        if (Owner == NameOwner.Software)
        {
            Owner = NameOwner.WebsiteName;
        }

        // A change of case alone keeps the hash, so it keeps the verification.
        if (!string.Equals(PairHash, changed.PairHash, StringComparison.Ordinal))
        {
            Reset(changed);
        }

        return Result.Success;
    }

    public ErrorOr<Success> ReturnToSoftware(
        int? softwareRecordId, string reason, string actorId, string actorName, DateTimeOffset now)
    {
        if (softwareRecordId is null)
        {
            return TinProfileErrors.NoSoftwareRecord;
        }

        if (Status == TinStatus.Pending)
        {
            return TinProfileErrors.CheckPending;
        }

        if (!HoldsName && Status != TinStatus.Failed)
        {
            return TinProfileErrors.NotReturnable;
        }

        var entry = BowlerTaxHistoryEntry.Create(BowlerId, TaxProfileAction.ReturnedToSoftware, reason, actorId, actorName, now);

        if (entry.IsError)
        {
            return entry.Errors;
        }

        _history.Add(entry.Value);
        _differences.Clear();

        // The hashes and tries stay, so a return cannot refill them.
        Owner = NameOwner.Software;
        Status = TinStatus.Unverified;
        ClearRequest();
        ClearVerification();
        LastErrorCode = null;

        return Result.Success;
    }

    /// <summary>True when the list changed. A repeat keeps the first-seen and alerted times.</summary>
    public bool RecordDifference(OwnedField field, DateTimeOffset now)
    {
        if (_differences.Any(difference => difference.Field == field))
        {
            return false;
        }

        _differences.Add(BowlerTaxDifference.Create(BowlerId, field, now).Value);

        return true;
    }

    public bool ClearDifference(OwnedField field)
        => _differences.RemoveAll(difference => difference.Field == field) > 0;

    private bool IsAwaiting(Guid requestId) => Status == TinStatus.Pending && RequestId == requestId;

    private void GiveBack(TinStatus status, string errorCode)
    {
        AttemptsUsed = (short)Math.Max(0, AttemptsUsed - 1);
        Status = status;
        ClearRequest();
        LastErrorCode = errorCode;
    }

    // Only a new SSN brings new tries.
    private void Reset(TinFingerprint current)
    {
        if (!string.Equals(SsnHash, current.SsnHash, StringComparison.Ordinal))
        {
            AttemptsUsed = 0;
            LastAttemptAtUtc = null;
        }

        PairHash = current.PairHash;
        SsnHash = current.SsnHash;
        Status = TinStatus.Unverified;
        LastErrorCode = null;
        ClearRequest();
        ClearVerification();
    }

    private void ClearRequest()
    {
        RequestId = null;
        SubmissionId = null;
        RecordId = null;
    }

    private void ClearVerification()
    {
        VerifiedAtUtc = null;
        VerifiedBy = null;
        VerifiedByName = null;
        VerificationReason = null;
    }
}