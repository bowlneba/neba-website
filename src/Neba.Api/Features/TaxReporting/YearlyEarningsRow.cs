using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>One bowler's earnings for a tax year, as the list shows them.</summary>
internal sealed record YearlyEarningsRow
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required YearlyEarningsTotal Earnings { get; init; }

    public required bool IsAtOrOverThreshold { get; init; }

    public required bool HasSsnOnFile { get; init; }

    public required IReadOnlyCollection<LeftOutReason> LeftOutReasons { get; init; }

    /// <summary>18 or under on December 31 of the year. False with no birth date on file.</summary>
    public required bool IsEighteenOrUnder { get; init; }
}