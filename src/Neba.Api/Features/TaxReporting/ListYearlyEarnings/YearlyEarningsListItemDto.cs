using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed record YearlyEarningsListItemDto
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required decimal Total { get; init; }

    public required decimal TournamentPrizeMoney { get; init; }

    public required decimal SeriesPayouts { get; init; }

    public required bool IsAtOrOverThreshold { get; init; }

    public required bool HasSsnOnFile { get; init; }

    public required IReadOnlyCollection<string> LeftOutReasons { get; init; }

    public required string TinStatus { get; init; }

    public required bool DiffersFromSoftware { get; init; }

    public required bool IsEighteenOrUnder { get; init; }
}