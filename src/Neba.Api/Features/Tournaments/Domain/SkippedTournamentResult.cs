using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// A Software result row the last sync left out of a tournament's results, stored by the Software's bowler id,
/// never by name. Built and changed only through the owning <see cref="Tournament"/>. Dropped at Software sunset.
/// </summary>
public sealed class SkippedTournamentResult
{
    /// <summary>Longest stored error code.</summary>
    public const int ErrorCodeMaxLength = 100;

    /// <summary>Largest amount numeric(9,2) holds.</summary>
    public const decimal MaxSoftwarePrizeMoney = 9_999_999.99m;

    /// <summary>The Software's bowler id. With the tournament, the key.</summary>
    public required int LegacyBowlerId { get; init; }

    /// <summary>Why the row was left out.</summary>
    public SkippedResultReason Reason { get; private set; } = SkippedResultReason.UnmappedBowler;

    /// <summary>How many Software rows were left out for this bowler. More than one only for duplicates.</summary>
    public int RowCount { get; private set; }

    /// <summary>The Software's prize money across those rows.</summary>
    public decimal SoftwarePrizeMoney { get; private set; }

    /// <summary>The refusing error's code, for <see cref="SkippedResultReason.Rejected"/> only. Never the description.</summary>
    public string? ErrorCode { get; private set; }

    /// <summary>
    /// The scholarship mark of the result this skip removed, so a later sync can put it back. Null when none was removed.
    /// </summary>
    public bool? RemovedScholarship { get; private set; }

    private SkippedTournamentResult()
    { }

    internal static ErrorOr<SkippedTournamentResult> Create(
        int legacyBowlerId, SkippedResultReason reason, int rowCount, decimal softwarePrizeMoney, string? errorCode)
    {
        var problems = Problems(legacyBowlerId, reason, rowCount, softwarePrizeMoney, errorCode);

        return problems.Count > 0
            ? problems
            : new SkippedTournamentResult
            {
                LegacyBowlerId = legacyBowlerId,
                Reason = reason,
                RowCount = rowCount,
                SoftwarePrizeMoney = softwarePrizeMoney,
                ErrorCode = errorCode,
            };
    }

    /// <summary>Updates in place. The aggregate matches rows by <see cref="LegacyBowlerId"/>, so the key never changes.</summary>
    internal ErrorOr<Updated> Update(SkippedResultReason reason, int rowCount, decimal softwarePrizeMoney, string? errorCode)
    {
        var problems = Problems(LegacyBowlerId, reason, rowCount, softwarePrizeMoney, errorCode);
        if (problems.Count > 0)
        {
            return problems;
        }

        Reason = reason;
        RowCount = rowCount;
        SoftwarePrizeMoney = softwarePrizeMoney;
        ErrorCode = errorCode;

        return Result.Updated;
    }

    internal void KeepScholarship(bool isScholarship) => RemovedScholarship = isScholarship;

    private static List<Error> Problems(
        int legacyBowlerId, SkippedResultReason reason, int rowCount, decimal softwarePrizeMoney, string? errorCode)
    {
        ArgumentNullException.ThrowIfNull(reason);

        List<Error> problems = [];

        if (legacyBowlerId <= 0)
        {
            problems.Add(SkippedTournamentResultErrors.LegacyBowlerIdInvalid(legacyBowlerId));
        }

        if (rowCount <= 0)
        {
            problems.Add(SkippedTournamentResultErrors.RowCountInvalid(rowCount));
        }

        // A negative Software Payout is bad data to fix in the Software, so it is refused here; the table's check matches.
        if (softwarePrizeMoney is < 0 or > MaxSoftwarePrizeMoney)
        {
            problems.Add(SkippedTournamentResultErrors.SoftwarePrizeMoneyInvalid);
        }

        if (reason == SkippedResultReason.Rejected)
        {
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                problems.Add(SkippedTournamentResultErrors.ErrorCodeRequired);
            }
            else if (errorCode.Length > ErrorCodeMaxLength)
            {
                problems.Add(SkippedTournamentResultErrors.ErrorCodeTooLong(errorCode.Length));
            }
        }
        else if (errorCode is not null)
        {
            problems.Add(SkippedTournamentResultErrors.ErrorCodeNotAllowed(reason));
        }

        return problems;
    }
}