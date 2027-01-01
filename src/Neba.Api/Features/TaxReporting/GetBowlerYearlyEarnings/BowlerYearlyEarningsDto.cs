using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

internal sealed record BowlerYearlyEarningsDto
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required int Year { get; init; }

    public required bool CanTakeScholarship { get; init; }

    public required IReadOnlyCollection<TournamentEarningDto> Tournaments { get; init; }

    public required IReadOnlyCollection<SeriesPayoutEarningDto> SeriesPayouts { get; init; }

    public required IReadOnlyCollection<SidePrizeEarningDto> SidePrizes { get; init; }

    public required IReadOnlyCollection<SideFundEarningDto> SideFundEarnings { get; init; }
}

internal sealed record SidePrizeEarningDto
{
    public required TournamentId TournamentId { get; init; }

    public required string TournamentName { get; init; }

    public required DateOnly EndDate { get; init; }

    public required string Kind { get; init; }

    public required decimal Amount { get; init; }

    public required bool IsScholarship { get; init; }
}

internal sealed record SideFundEarningDto
{
    public required TournamentId TournamentId { get; init; }

    public required string TournamentName { get; init; }

    public required DateOnly EndDate { get; init; }

    public required string FundName { get; init; }

    public required decimal Amount { get; init; }

    public required bool IsScholarship { get; init; }
}

internal sealed record TournamentEarningDto
{
    public required TournamentId TournamentId { get; init; }

    public required string TournamentName { get; init; }

    public required DateOnly EndDate { get; init; }

    public required int Place { get; init; }

    public required decimal Amount { get; init; }

    public required bool IsScholarship { get; init; }
}

internal sealed record SeriesPayoutEarningDto
{
    public required SeriesId SeriesId { get; init; }

    public required string SeriesName { get; init; }

    public required DateOnly PayoutDate { get; init; }

    public required int Position { get; init; }

    public required decimal Amount { get; init; }
}