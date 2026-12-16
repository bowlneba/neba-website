using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>What the website knows about a tax year, read once for <see cref="TaxYearReadiness.Evaluate"/>.</summary>
internal sealed record TaxYearReadinessFacts
{
    public required int Year { get; init; }

    public required bool HasThreshold { get; init; }

    /// <summary>Every tournament whose end date falls in the year, any status.</summary>
    public required IReadOnlyCollection<ReadinessTournamentFacts> Tournaments { get; init; }

    /// <summary>Every Series with a Finale date or a stage tournament end date in the year.</summary>
    public required IReadOnlyCollection<SeriesPayoutFacts> Series { get; init; }

    /// <summary>Skipped result rows of the year's tournaments.</summary>
    public required IReadOnlyCollection<SkippedResultFacts> SkippedResults { get; init; }

    /// <summary>Bowlers who need a tax form and have no verified name and SSN.</summary>
    public required IReadOnlyCollection<LinkedBowler> UnverifiedBowlers { get; init; }
}

internal sealed record ReadinessTournamentFacts(
    TournamentId Id, string Name, DateOnly EndDate, TournamentStatus Status, bool ResultsRecorded);

internal sealed record SkippedResultFacts(
    TournamentId TournamentId,
    string TournamentName,
    int LegacyBowlerId,
    LinkedBowler? Bowler,
    SkippedResultReason Reason,
    int RowCount,
    decimal SoftwarePrizeMoney);

/// <summary>A website bowler found by legacy id, with the name shown last name first.</summary>
internal sealed record LinkedBowler(BowlerId BowlerId, string ListName);