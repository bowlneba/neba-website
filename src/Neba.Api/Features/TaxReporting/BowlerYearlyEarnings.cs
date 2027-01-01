using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Where one bowler's earnings for a tax year came from.</summary>
internal sealed record BowlerYearlyEarnings
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    /// <summary>Under 18 on January 1 of the year, so a tournament prize may be scholarship money.</summary>
    public required bool CanTakeScholarship { get; init; }

    public required IReadOnlyCollection<TournamentEarningRow> Tournaments { get; init; }

    public required IReadOnlyCollection<SeriesPayoutEarningRow> SeriesPayouts { get; init; }

    /// <summary>Side prizes that count as earnings, scholarship ones included.</summary>
    public required IReadOnlyCollection<SidePrizeEarningRow> SidePrizes { get; init; }

    /// <summary>Side prize fund wins, scholarship ones included.</summary>
    public required IReadOnlyCollection<SideFundEarningRow> SideFunds { get; init; }
}
