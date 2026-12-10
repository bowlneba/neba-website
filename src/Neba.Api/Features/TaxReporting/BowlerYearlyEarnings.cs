using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Where one bowler's earnings for a tax year came from.</summary>
internal sealed record BowlerYearlyEarnings
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required IReadOnlyCollection<TournamentEarningRow> Tournaments { get; init; }

    public required IReadOnlyCollection<SeriesPayoutEarningRow> SeriesPayouts { get; init; }
}
