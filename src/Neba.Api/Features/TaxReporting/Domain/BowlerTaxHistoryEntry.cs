using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// A record of who took an action on a bowler's tax profile, when and why. Kept for good.
/// </summary>
internal sealed class BowlerTaxHistoryEntry
{
    public const int MaxReasonLength = 500;

    private BowlerTaxHistoryEntry()
    {
    }

    public BowlerId BowlerId { get; private init; }

    public TaxProfileAction Action { get; private init; } = null!;

    public string Reason { get; private init; } = null!;

    public string PerformedBy { get; private init; } = null!;

    [PersonalData]
    public string PerformedByName { get; private init; } = null!;

    public DateTimeOffset PerformedAtUtc { get; private init; }

    internal static ErrorOr<BowlerTaxHistoryEntry> Create(
        BowlerId bowlerId,
        TaxProfileAction action,
        string reason,
        string performedBy,
        string performedByName,
        DateTimeOffset at)
    {
        var trimmed = reason?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return TinProfileErrors.ReasonRequired;
        }

        return trimmed.Length > MaxReasonLength
            ? TinProfileErrors.ReasonTooLong
            : new BowlerTaxHistoryEntry
            {
                BowlerId = bowlerId,
                Action = action,
                Reason = trimmed,
                PerformedBy = performedBy,
                PerformedByName = performedByName,
                PerformedAtUtc = at,
            };
    }
}