using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One bowler's return for a form and tax year, with what was sent kept as sent.</summary>
internal sealed class TaxReturn
    : AggregateRoot
{
    public const int MaxAddressReasonLength = 500;

    public const int MaxErrorCodeLength = 40;

    public const int MaxErrorFieldLength = 100;

    public const int MaxVendorIdLength = 50;

    /// <summary>How long a lost create is left alone before its draft is given up.</summary>
    public static readonly TimeSpan RecoveryGrace = TimeSpan.FromMinutes(15);

    /// <summary>How long a sent return may still show as a draft at the vendor.</summary>
    public static readonly TimeSpan UnsentWait = TimeSpan.FromHours(24);

    /// <summary>How long an unclear mail order waits before staff may order again.</summary>
    public static readonly TimeSpan MailResultWait = TimeSpan.FromHours(24);

    private TaxReturn()
    {
    }

    public TaxReturnId Id { get; private init; }

    public TaxForm Form { get; private init; } = null!;

    public int TaxYear { get; private init; }

    public BowlerId BowlerId { get; private init; }

    public TaxReturnStatus Status { get; private set; } = TaxReturnStatus.Preparing;

    public DateTimeOffset StatusChangedAtUtc { get; private set; }

    public DateTimeOffset? StatusCheckedAtUtc { get; private set; }

    [PrivateData]
    public RecipientName RecipientName { get; private init; } = null!;

    [PrivateData]
    public RecipientAddress RecipientAddress { get; private init; } = null!;

    [PrivateData]
    public string? RecipientEmail { get; private init; }

    [PrivateData]
    public ReturnAmounts Amounts { get; private init; } = null!;

    [PrivateData]
    public string SsnHash { get; private init; } = null!;

    [PrivateData]
    public string? AddressOverrideReason { get; private init; }

    public TaxFilingId PreparedFilingId { get; private init; }

    public TaxFilingId? FiledFilingId { get; private set; }

    public TaxFilingId? DiscardedFilingId { get; private set; }

    /// <summary>Set when the draft was sent from TaxBandits' own portal.</summary>
    public DateTimeOffset? SentOutsideAtUtc { get; private set; }

    public string? SubmissionId { get; private set; }

    public string? RecordId { get; private set; }

    public string? ErrorCode { get; private set; }

    public string? ErrorField { get; private set; }

    public DeliveryMethod DeliveryMethod { get; private init; } = null!;

    public OnlineAccessStatus? OnlineAccessStatus { get; private set; }

    public ConsentStatus? ConsentStatus { get; private set; }

    public DateTimeOffset? ConsentCheckedAtUtc { get; private set; }

    public TaxFilingId? MailFilingId { get; private set; }

    public DateTimeOffset? MailRequestedAtUtc { get; private set; }

    public DateTimeOffset? MailOrderedAtUtc { get; private set; }

    public MailingStatus? MailingStatus { get; private set; }

    public DateTimeOffset? EarningsChangedAtUtc { get; private set; }

    public DateTimeOffset? EarningsChangedAlertedAtUtc { get; private set; }

    [PrivateData]
    public decimal? CorrectedTotal { get; private set; }

    public string? CorrectedBy { get; private set; }

    public DateTimeOffset? CorrectedAtUtc { get; private set; }

    public DateTimeOffset? RejectedAlertedAtUtc { get; private set; }

    public DateTimeOffset? StuckAlertedAtUtc { get; private set; }

    public DateTimeOffset? UnknownStatusAlertedAtUtc { get; private set; }

    public DateTimeOffset? MailFailedAlertedAtUtc { get; private set; }

    public DateTimeOffset? FoundSentAlertedAtUtc { get; private set; }

    /// <summary>When the vendor's answer moved the return back, so staff must be told.</summary>
    public DateTimeOffset? ResetAtUtc { get; private set; }

    public DateTimeOffset? ResetAlertedAtUtc { get; private set; }

    /// <summary>The row version. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    public bool CanDiscard => Status == TaxReturnStatus.Prepared || Status == TaxReturnStatus.Error;

    public bool NeedsCorrection => Status.IsSent && EarningsChangedAtUtc is not null;

    /// <summary>Sent by email only, not consented, and no mail ordered.</summary>
    public bool NeedsMail
        => Status.IsSent
            && DeliveryMethod == DeliveryMethod.OnlineAccess
            && ConsentStatus != ConsentStatus.Consented
            && MailOrderedAtUtc is null;

    public static ErrorOr<TaxReturn> Create(
        TaxFiling filing,
        BowlerId bowlerId,
        TaxReturnDraftInput input,
        DeliveryMethod delivery,
        bool addressIsVerified,
        string? addressOverrideReason,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(filing);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(delivery);

        if (filing.Kind != TaxFilingKind.Prepare)
        {
            return TaxReturnErrors.FilingMismatch;
        }

        var reason = string.IsNullOrWhiteSpace(addressOverrideReason) ? null : addressOverrideReason.Trim();

        if (reason is null && !addressIsVerified)
        {
            return TaxReturnErrors.AddressReasonRequired;
        }

        if (reason is not null && addressIsVerified)
        {
            return TaxReturnErrors.AddressReasonNotWanted;
        }

        if (reason is { Length: > MaxAddressReasonLength })
        {
            return TaxReturnErrors.AddressReasonTooLong;
        }

        if (delivery.IncludesEmail && string.IsNullOrWhiteSpace(input.Email))
        {
            return TaxReturnErrors.EmailRequired;
        }

        return new TaxReturn
        {
            Id = TaxReturnId.New(),
            Form = filing.Form,
            TaxYear = filing.TaxYear,
            BowlerId = bowlerId,
            StatusChangedAtUtc = now,
            RecipientName = input.Name,
            RecipientAddress = input.Address,
            RecipientEmail = input.Email,
            Amounts = input.Amounts,
            SsnHash = input.SsnHash,
            AddressOverrideReason = reason,
            PreparedFilingId = filing.Id,
            DeliveryMethod = delivery,
        };
    }

    public TaxReturnDraftInput ReadDraftInput()
        => new(RecipientName, RecipientAddress, RecipientEmail, Amounts, SsnHash);

    public ErrorOr<Success> RecordCreated(string submissionId, string recordId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(submissionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordId);

        var moved = Transition(TaxReturnStatus.Preparing, TaxReturnStatus.Prepared, now);

        if (!moved.IsError)
        {
            SubmissionId = submissionId;
            RecordId = recordId;
        }

        return moved;
    }

    public ErrorOr<Success> RefuseCreate(string? code, string? field, DateTimeOffset now)
        => Refuse(TaxReturnStatus.Preparing, code, field, now);

    /// <summary>For a create that was certainly not sent.</summary>
    public ErrorOr<Success> AbandonUnsent(DateTimeOffset now)
        => Transition(TaxReturnStatus.Preparing, TaxReturnStatus.Discarded, now);

    public bool CanAbandonLost(DateTimeOffset now)
        => Status == TaxReturnStatus.Preparing && now - StatusChangedAtUtc >= RecoveryGrace;

    /// <summary>For an unclear create the vendor still does not list after the grace period.</summary>
    public ErrorOr<Success> AbandonLost(DateTimeOffset now)
        => CanAbandonLost(now)
            ? Transition(TaxReturnStatus.Preparing, TaxReturnStatus.Discarded, now)
            : TaxReturnErrors.InvalidTransition(Status);

    /// <summary>For an unclear create whose unknown vendor drafts were all deleted. Call only after that.</summary>
    public ErrorOr<Success> DiscardAfterOrphanDelete(DateTimeOffset now)
    {
        if (!CanAbandonLost(now))
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        MoveTo(TaxReturnStatus.Discarded, now);
        MarkReset(now);

        return Result.Success;
    }

    /// <summary>For a send with an unclear result whose record the vendor calls deleted.</summary>
    public ErrorOr<Success> DiscardDeletedAtVendor(DateTimeOffset now)
    {
        var moved = Transition(TaxReturnStatus.Filing, TaxReturnStatus.Discarded, now);

        if (!moved.IsError)
        {
            MarkReset(now);
        }

        return moved;
    }

    /// <summary>For a Filed row the vendor still holds as a draft after <see cref="UnsentWait"/>.</summary>
    public ErrorOr<Success> ReturnToPrepared(DateTimeOffset now)
    {
        if (Status != TaxReturnStatus.Filed || now - StatusChangedAtUtc < UnsentWait)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        // It was not sent, so nothing recorded about a sent copy holds.
        SentOutsideAtUtc = null;
        FoundSentAlertedAtUtc = null;
        MailFilingId = null;
        MailRequestedAtUtc = null;
        MailOrderedAtUtc = null;
        MailingStatus = null;
        EarningsChangedAtUtc = null;
        EarningsChangedAlertedAtUtc = null;
        CorrectedTotal = null;
        CorrectedBy = null;
        CorrectedAtUtc = null;
        MoveTo(TaxReturnStatus.Prepared, now);
        MarkReset(now);

        return Result.Success;
    }

    /// <summary>Fixes the set of drafts a File job sends.</summary>
    public ErrorOr<Success> StampForFiling(TaxFiling filing)
    {
        ArgumentNullException.ThrowIfNull(filing);

        if (!Accepts(filing, TaxFilingKind.File))
        {
            return TaxReturnErrors.FilingMismatch;
        }

        if (Status != TaxReturnStatus.Prepared)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        FiledFilingId = filing.Id;

        return Result.Success;
    }

    public ErrorOr<Success> MarkFiling(TaxFilingId filingId, DateTimeOffset now)
        => FiledFilingId == filingId
            ? Transition(TaxReturnStatus.Prepared, TaxReturnStatus.Filing, now)
            : TaxReturnErrors.FilingMismatch;

    /// <summary>For a confirmed send, or a per-record "already transmitted".</summary>
    public ErrorOr<Success> MarkFiled(DateTimeOffset now)
        => Transition(TaxReturnStatus.Filing, TaxReturnStatus.Filed, now);

    /// <summary>For a draft or errored row that the vendor says was sent.</summary>
    public ErrorOr<Success> MarkSentOutside(DateTimeOffset now)
    {
        if (!CanDiscard)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        if (RecordId is null)
        {
            return TaxReturnErrors.NoVendorRecord;
        }

        SentOutsideAtUtc = now;
        ErrorCode = null;
        ErrorField = null;
        MoveTo(TaxReturnStatus.Filed, now);

        return Result.Success;
    }

    /// <summary>For no credit, not sent, or a status check that says the record is still a draft.</summary>
    public ErrorOr<Success> RevertToPrepared(DateTimeOffset now)
        => Transition(TaxReturnStatus.Filing, TaxReturnStatus.Prepared, now);

    public ErrorOr<Success> RefuseTransmit(string? code, string? field, DateTimeOffset now)
        => Refuse(TaxReturnStatus.Filing, code, field, now);

    public ErrorOr<Success> Accept(DateTimeOffset now)
        => Transition(TaxReturnStatus.Filed, TaxReturnStatus.Accepted, now);

    public ErrorOr<Success> Reject(string? code, string? field, DateTimeOffset now)
    {
        var moved = Transition(TaxReturnStatus.Filed, TaxReturnStatus.Rejected, now);

        if (!moved.IsError)
        {
            SetError(code, field);
        }

        return moved;
    }

    /// <summary>Call only after the vendor confirms the delete.</summary>
    public ErrorOr<Success> Discard(TaxFiling filing, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(filing);

        if (!Accepts(filing, TaxFilingKind.Discard) && !Accepts(filing, TaxFilingKind.Prepare))
        {
            return TaxReturnErrors.FilingMismatch;
        }

        if (!CanDiscard)
        {
            return TaxReturnErrors.NotDraft;
        }

        DiscardedFilingId = filing.Id;
        MoveTo(TaxReturnStatus.Discarded, now);

        return Result.Success;
    }

    public void RecordStatusCheck(DateTimeOffset now) => StatusCheckedAtUtc = now;

    /// <summary>A null value says nothing new. Consent is never taken back.</summary>
    public void RecordOnlineAccess(OnlineAccessStatus? onlineAccess, ConsentStatus? consent, DateTimeOffset now)
    {
        if (!Status.IsSent)
        {
            return;
        }

        OnlineAccessStatus = onlineAccess ?? OnlineAccessStatus;

        if (consent is null)
        {
            return;
        }

        ConsentCheckedAtUtc = now;

        if (ConsentStatus != ConsentStatus.Consented)
        {
            ConsentStatus = consent;
        }
    }

    /// <summary>A started mailing settles an unclear order.</summary>
    public void RecordMailingStatus(MailingStatus status, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(status);

        MailingStatus = status;

        if (status == MailingStatus.Initiated)
        {
            MailOrderedAtUtc ??= now;
        }
    }

    /// <summary>Whether staff may order a mailed copy now.</summary>
    public bool CanOrderMail(DateTimeOffset now)
        => NeedsMail && (MailRequestedAtUtc is not { } requestedAt || now - requestedAt >= MailResultWait);

    /// <summary>Saves the intent to order mail. <paramref name="filing"/> is null for the automatic order.</summary>
    public ErrorOr<Success> RequestMail(TaxFiling? filing, DateTimeOffset now)
    {
        if (filing is not null && !Accepts(filing, TaxFilingKind.Mail))
        {
            return TaxReturnErrors.FilingMismatch;
        }

        if (!Status.IsSent)
        {
            return TaxReturnErrors.NotSent;
        }

        if (DeliveryMethod != DeliveryMethod.OnlineAccess)
        {
            return TaxReturnErrors.NotEmailDelivery;
        }

        if (ConsentStatus == ConsentStatus.Consented)
        {
            return TaxReturnErrors.Consented;
        }

        if (MailOrderedAtUtc is not null)
        {
            return TaxReturnErrors.MailAlreadyOrdered;
        }

        // The automatic order never repeats an unclear one. Staff may after the wait.
        if (MailRequestedAtUtc is { } requestedAt && (filing is null || now - requestedAt < MailResultWait))
        {
            return TaxReturnErrors.MailResultUnknown;
        }

        MailFilingId = filing?.Id;
        MailRequestedAtUtc = now;

        return Result.Success;
    }

    public void ConfirmMailOrdered(DateTimeOffset now)
    {
        if (MailRequestedAtUtc is not null)
        {
            MailOrderedAtUtc ??= now;
        }
    }

    /// <summary>For an order the vendor certainly did not take.</summary>
    public void ClearMailRequest()
    {
        if (MailOrderedAtUtc is null)
        {
            MailFilingId = null;
            MailRequestedAtUtc = null;
        }
    }

    /// <summary>True when this call newly flags the return.</summary>
    public bool CheckEarnings(decimal currentTotal, DateTimeOffset now)
    {
        if (!Status.IsSent)
        {
            return false;
        }

        if (currentTotal == (CorrectedTotal ?? Amounts.Total))
        {
            // Earnings went back to what is on file, so nothing needs correcting.
            EarningsChangedAtUtc = null;
            EarningsChangedAlertedAtUtc = null;

            return false;
        }

        if (EarningsChangedAtUtc is not null)
        {
            return false;
        }

        EarningsChangedAtUtc = now;

        return true;
    }

    public ErrorOr<Success> MarkCorrected(decimal currentTotal, string actorId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);

        if (!Status.IsSent)
        {
            return TaxReturnErrors.NotSent;
        }

        if (EarningsChangedAtUtc is null)
        {
            // A repeat of the button succeeds.
            return CorrectedAtUtc is null ? TaxReturnErrors.NotFlagged : Result.Success;
        }

        CorrectedTotal = currentTotal;
        CorrectedBy = actorId;
        CorrectedAtUtc = now;
        EarningsChangedAtUtc = null;
        EarningsChangedAlertedAtUtc = null;

        return Result.Success;
    }

    public void MarkEarningsAlerted(DateTimeOffset now) => EarningsChangedAlertedAtUtc = now;

    public bool IsAlerted(TaxReturnAlert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);

        if (alert == TaxReturnAlert.Rejected)
        {
            return RejectedAlertedAtUtc is not null;
        }

        if (alert == TaxReturnAlert.Stuck)
        {
            return StuckAlertedAtUtc is not null;
        }

        if (alert == TaxReturnAlert.UnknownStatus)
        {
            return UnknownStatusAlertedAtUtc is not null;
        }

        if (alert == TaxReturnAlert.Reset)
        {
            return ResetAlertedAtUtc is not null;
        }

        return alert == TaxReturnAlert.MailFailed
            ? MailFailedAlertedAtUtc is not null
            : FoundSentAlertedAtUtc is not null;
    }

    public void MarkAlerted(TaxReturnAlert alert, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(alert);

        if (alert == TaxReturnAlert.Rejected)
        {
            RejectedAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.Stuck)
        {
            StuckAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.UnknownStatus)
        {
            UnknownStatusAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.MailFailed)
        {
            MailFailedAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.Reset)
        {
            ResetAlertedAtUtc = now;
        }
        else
        {
            FoundSentAlertedAtUtc = now;
        }
    }

    private void MarkReset(DateTimeOffset now)
    {
        ResetAtUtc = now;
        ResetAlertedAtUtc = null;
    }

    private static string? Cut(string? value, int max)
        => value is not null && value.Length > max ? value[..max] : value;

    private bool Accepts(TaxFiling filing, TaxFilingKind kind)
        => filing.Kind == kind && filing.Form == Form && filing.TaxYear == TaxYear;

    private ErrorOr<Success> Transition(TaxReturnStatus from, TaxReturnStatus to, DateTimeOffset now)
    {
        if (Status != from)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        MoveTo(to, now);

        return Result.Success;
    }

    private ErrorOr<Success> Refuse(TaxReturnStatus from, string? code, string? field, DateTimeOffset now)
    {
        var moved = Transition(from, TaxReturnStatus.Error, now);

        if (!moved.IsError)
        {
            SetError(code, field);
        }

        return moved;
    }

    private void SetError(string? code, string? field)
    {
        ErrorCode = Cut(code, MaxErrorCodeLength);
        ErrorField = Cut(field, MaxErrorFieldLength);
    }

    private void MoveTo(TaxReturnStatus status, DateTimeOffset now)
    {
        Status = status;
        StatusChangedAtUtc = now;

        // These belong to the old status, so a new one can alert again.
        StuckAlertedAtUtc = null;
        UnknownStatusAlertedAtUtc = null;
    }
}