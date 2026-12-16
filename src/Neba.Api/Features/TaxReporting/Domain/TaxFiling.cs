using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One staff action on returns: who, when, with what proof, and how it ended.</summary>
internal sealed class TaxFiling
    : AggregateRoot
{
    /// <summary>A filing still queued or running after this long is failed.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(30);

    private TaxFiling()
    {
    }

    public TaxFilingId Id { get; private init; }

    public TaxForm Form { get; private init; } = null!;

    public int TaxYear { get; private init; }

    public TaxFilingKind Kind { get; private init; } = null!;

    public TaxFilingState State { get; private set; } = TaxFilingState.Queued;

    public string RequestedBy { get; private init; } = null!;

    [PrivateData]
    public string RequestedByName { get; private init; } = null!;

    public DateTimeOffset TwoFactorAcceptedAtUtc { get; private init; }

    public DateTimeOffset RequestedAtUtc { get; private init; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public int ReturnCount { get; private init; }

    [PrivateData]
    public decimal TotalAmount { get; private init; }

    public TaxFilingFailure? FailureCode { get; private set; }

    public DateTimeOffset? AlertedAtUtc { get; private set; }

    /// <summary>The row version. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    public static ErrorOr<TaxFiling> Create(
        TaxFilingKind kind, TaxForm form, int taxYear, FilingActor actor, int returnCount, decimal totalAmount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(actor.Id)
            || string.IsNullOrWhiteSpace(actor.Name)
            || actor.TwoFactorAcceptedAtUtc is not { } acceptedAt)
        {
            return TaxFilingErrors.NotAuthorized;
        }

        if (returnCount <= 0)
        {
            return TaxFilingErrors.NoReturns;
        }

        return new TaxFiling
        {
            Id = TaxFilingId.New(),
            Kind = kind,
            Form = form,
            TaxYear = taxYear,
            RequestedBy = actor.Id,
            RequestedByName = actor.Name,
            TwoFactorAcceptedAtUtc = acceptedAt,
            RequestedAtUtc = now,
            ReturnCount = returnCount,
            TotalAmount = totalAmount,
        };
    }

    /// <summary>Only a queued filing starts, so a job that runs again sends nothing. Save before any vendor call.</summary>
    public ErrorOr<Success> Start(DateTimeOffset now)
    {
        if (State != TaxFilingState.Queued)
        {
            return TaxFilingErrors.NotQueued;
        }

        // Checked again for a row written some other way.
        if (string.IsNullOrWhiteSpace(RequestedBy) || TwoFactorAcceptedAtUtc == default)
        {
            return TaxFilingErrors.NotAuthorized;
        }

        State = TaxFilingState.Running;
        StartedAtUtc = now;

        return Result.Success;
    }

    public ErrorOr<Success> Complete(DateTimeOffset now)
        => Finish(TaxFilingState.Completed, null, now);

    public ErrorOr<Success> Fail(TaxFilingFailure failure, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return Finish(TaxFilingState.Failed, failure, now);
    }

    public bool IsStuck(DateTimeOffset now)
        => !State.IsFinished && now - (StartedAtUtc ?? RequestedAtUtc) > StuckAfter;

    public void MarkAlerted(DateTimeOffset now) => AlertedAtUtc = now;

    private ErrorOr<Success> Finish(TaxFilingState state, TaxFilingFailure? failure, DateTimeOffset now)
    {
        if (State.IsFinished)
        {
            return TaxFilingErrors.AlreadyFinished;
        }

        State = state;
        FailureCode = failure;
        CompletedAtUtc = now;

        return Result.Success;
    }
}
